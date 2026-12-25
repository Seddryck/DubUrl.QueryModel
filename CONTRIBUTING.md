# Contributing to DubUrl.QueryModel

Start with [the model and build guide](README.md) and [repository conventions](AGENTS.md). Use a dedicated task branch based on origin/main. Submit a pull request with a Conventional Commit title, focused validation and a closing reference for each issue. Please follow the [code of conduct](CODE_OF_CONDUCT.md) and [security policy](SECURITY.md).

Install the .NET 10 SDK, .NET 8 and 9 runtimes, PowerShell 7, commitlint and its conventional configuration. Enable the repository hook with `git config --local core.hooksPath .githooks`. Keep headers between 10 and 72 characters and body lines within 72 characters.

The model accepts immutable data. Add tests for invalid input, equality, order and caller mutation when adding nodes. Keep SQL parsing, schema ownership, binding, execution and provider policy in their consumers. Run the package verification in the README before submitting a change.

## Build and release decisions

| Dimension | Evidence and decision |
| --- | --- |
| Frameworks | Directory.Build.props follows the sibling libraries on .NET 8, 9 and 10. The solution uses the stable .NET 10 SDK and tests each runtime. |
| Runners | One Ubuntu job builds and tests the portable managed library. No platform APIs or drivers require database or operating system jobs. |
| Distribution | One AnyCPU NuGet package contains all three assemblies. There are no native assets, architecture, libc or RID variants. |
| Inputs | The readme and icon are tracked. There are no generated prerequisites. The SDK supplies deterministic builds. Only the test project restores test tooling. |
| Versions | GitVersion 6.6.0 calculates one version per commit. Local builds default to 0.1.0. |
| Releases | A maintainer creates a matching v-prefixed tag on main history. Publishing requires NuGet trusted publishing and the repository variable ENABLE_NUGET_PUBLISHING set to true. Only the publish job receives identity-token permission. It downloads the validated artifact. |
| Verification | The same script checks evaluated references, resolved libraries, manifest, exact payload, broken fixtures and a clean consumer before any release. |

The initial files and icon come from [DubUrl.BulkCopy](https://github.com/Seddryck/DubUrl.BulkCopy) and the hooks follow the conventions in [DubUrl.Schema](https://github.com/Seddryck/DubUrl.Schema) and [Expressif](https://github.com/Seddryck/Expressif). The [CI skill](.github/skills/dotnet-ci-release/SKILL.md) is adapted for this package. The predicate validation and calendar rules derive from [DubUrl.Core](https://github.com/Seddryck/DubUrl/blob/main/DubUrl.Core/Querying/Templating/SqlPredicate.cs). These projects use the [Apache 2.0 licence](LICENSE).

The shared build files deliberately omit inherited reproducibility and analyzer packages, friend assemblies, provider setup and automatic release tagging. The repository uses the Node commitlint configuration and requires an explicit release tag.
