param(
    [Parameter(Mandatory)][string]$Package,
    [switch]$TestGuards
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$packagePath = (Resolve-Path $Package).Path
$root = Split-Path $PSScriptRoot
$project = Join-Path $root 'DubUrl.QueryModel/DubUrl.QueryModel.csproj'
$frameworks = (dotnet msbuild $project -nologo -getProperty:TargetFrameworks).Trim().Split(';')
$temp = (New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid()))).FullName

function Assert-References($path, $tfm) {
    $items = (dotnet msbuild $path -nologo "-p:TargetFramework=$tfm" -p:Configuration=Release -getItem:PackageReference,ProjectReference | ConvertFrom-Json).Items
    foreach ($kind in 'PackageReference', 'ProjectReference') {
        if ($items.$kind.Count) { throw "Forbidden $kind in $tfm - $($items.$kind.Identity)" }
    }
}

function Assert-Graph($path, $expected) {
    $assets = Get-Content $path -Raw | ConvertFrom-Json -AsHashtable
    $keys = @($assets.libraries.Keys)
    if (($keys -join ',') -cne $expected) { throw "Unexpected libraries in $path - $keys" }
    foreach ($graph in $assets.targets.Values) {
        if (($graph.Keys -join ',') -cne $expected) { throw "Unexpected resolved graph in $path" }
    }
}

function Assert-Package($path) {
    $zip = [IO.Compression.ZipFile]::OpenRead($path)
    try {
        $manifest = @($zip.Entries | Where-Object FullName -Like '*.nuspec')
        if ($manifest.Count -ne 1) { throw 'Expected a single manifest' }
        $reader = [IO.StreamReader]::new($manifest[0].Open())
        try { [xml]$xml = $reader.ReadToEnd() } finally { $reader.Dispose() }
        if ($xml.package.metadata.id -cne 'DubUrl.QueryModel') { throw 'Wrong package identity' }
        if ($xml.SelectNodes("//*[local-name()='dependency' or local-name()='frameworkAssembly' or local-name()='frameworkReference']").Count) {
            throw 'Forbidden manifest dependency'
        }
        $actual = @($zip.Entries.FullName | Where-Object { $_ -match '\.(dll|exe|so|dylib|winmd)$|^(lib|ref|runtimes|build|buildTransitive|analyzers)/' })
        $expected = @($frameworks | ForEach-Object { "lib/$_/DubUrl.QueryModel.dll" })
        if (Compare-Object $actual $expected -CaseSensitive) { throw "Unexpected package assets - $actual" }
        return $xml.package.metadata.version
    } finally { $zip.Dispose() }
}

function Assert-Rejected([scriptblock]$check, $message) {
    try { & $check }
    catch {
        if ($_.Exception.Message -notlike "$message*") { throw }
        Write-Host "Rejected fixture - $message"
        return
    }
    throw "Guard failed to detect $message"
}

try {
    foreach ($tfm in $frameworks) {
        Assert-References $project $tfm
        $resolved = (dotnet msbuild $project -nologo "-p:TargetFramework=$tfm" -p:Configuration=Release -target:ResolveReferences -getItem:ReferenceCopyLocalPaths | ConvertFrom-Json).Items
        if ($resolved.ReferenceCopyLocalPaths.Count) { throw "Unexpected runtime references for $tfm - $($resolved.ReferenceCopyLocalPaths.Identity)" }
    }
    Assert-Graph (Join-Path $root 'DubUrl.QueryModel/obj/project.assets.json') ''
    $version = Assert-Package $packagePath
    $feed = New-Item -ItemType Directory -Path (Join-Path $temp 'feed')
    Copy-Item $packagePath $feed.FullName
    # Some SDKs download older targeting packs instead of installing them beside the SDK.
    # Seed only those framework packs, never a general package source or global cache.
    $assets = Get-Content (Join-Path $root 'DubUrl.QueryModel/obj/project.assets.json') -Raw | ConvertFrom-Json -AsHashtable
    foreach ($framework in $assets.project.frameworks.Values) {
        foreach ($pack in $framework.downloadDependencies) {
            if ($pack.name -notin 'Microsoft.NETCore.App.Ref', 'Microsoft.AspNetCore.App.Ref', 'Microsoft.WindowsDesktop.App.Ref') {
                throw "Unexpected SDK download - $($pack.name)"
            }
            $id = $pack.name.ToLowerInvariant()
            $packVersion = $pack.version.TrimStart('[').Split(',')[0]
            foreach ($folder in $assets.packageFolders.Keys) {
                $cached = Join-Path $folder "$id/$packVersion/$id.$packVersion.nupkg"
                if (Test-Path -LiteralPath $cached) {
                    Copy-Item -LiteralPath $cached -Destination $feed.FullName
                    break
                }
            }
        }
    }
    $sample = Join-Path $temp 'Consumer.csproj'
    @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFrameworks>$($frameworks -join ';')</TargetFrameworks>
    <OutputType>Exe</OutputType>
    <UseAppHost>false</UseAppHost>
    <NuGetAudit>false</NuGetAudit>
  </PropertyGroup>
  <ItemGroup><PackageReference Include="DubUrl.QueryModel" Version="[$version]" /></ItemGroup>
</Project>
"@ | Set-Content $sample
    Copy-Item (Join-Path $root 'samples/Threshold.cs') (Join-Path $temp 'Program.cs')
    dotnet restore $sample --source $feed.FullName --packages (Join-Path $temp 'packages') --no-cache
    Assert-Graph (Join-Path $temp 'obj/project.assets.json') "DubUrl.QueryModel/$version"
    foreach ($tfm in $frameworks) {
        dotnet run --project $sample --framework $tfm --no-restore
    }
    if ($TestGuards) {
        $fixture = Join-Path $temp 'Fixture.csproj'
        Copy-Item $project $fixture
        foreach ($kind in 'PackageReference', 'ProjectReference') {
            "<Project><ItemGroup><$kind Include='Unexpected' PrivateAssets='all' /></ItemGroup></Project>" |
                Set-Content (Join-Path $temp 'Directory.Build.targets')
            Assert-Rejected { Assert-References $fixture $frameworks[0] } "Forbidden $kind"
        }
        foreach ($defect in 'dependency', 'assembly') {
            $bad = Join-Path $temp "$defect.nupkg"
            Copy-Item $packagePath $bad
            $zip = [IO.Compression.ZipFile]::Open($bad, 'Update')
            try {
                if ($defect -eq 'dependency') {
                    $zip.GetEntry('DubUrl.QueryModel.nuspec').Delete()
                    $writer = [IO.StreamWriter]::new($zip.CreateEntry('DubUrl.QueryModel.nuspec').Open())
                    $writer.Write('<package><metadata><id>DubUrl.QueryModel</id><dependencies><dependency id="Injected" version="1.0.0" /></dependencies></metadata></package>')
                    $writer.Dispose()
                    $message = 'Forbidden manifest dependency'
                } else {
                    $null = $zip.CreateEntry('lib/net8.0/Injected.dll')
                    $message = 'Unexpected package assets'
                }
            } finally { $zip.Dispose() }
            Assert-Rejected { Assert-Package $bad } $message
        }
    }
} finally {
    Remove-Item -LiteralPath $temp -Force -Recurse
}
