namespace DubUrl.QueryModel;

public abstract record Expression
{
    private protected Expression() { }
}

public sealed record Column : Expression
{
    public IReadOnlyList<string> Parts { get; }
    public string Name => Parts[^1];
    public string? Qualifier => Parts.Count > 1 ? Parts[^2] : null;

    public Column(string name, string? qualifier = null)
        : this(qualifier is null ? [name] : [qualifier, name]) { }

    private Column(IEnumerable<string> parts)
        => Parts = new Nodes<string>(parts.Select(part => Guard.Name(part)));

    /// <summary>Decoded components from the outermost qualifier through the column.</summary>
    public static Column FromParts(IEnumerable<string> parts)
        => new(parts ?? throw new ArgumentNullException(nameof(parts)));
}

public sealed record Literal : Expression
{
    public Type Type { get; }
    public object? Value { get; }

    public Literal(Type type, object? value)
    {
        ArgumentNullException.ThrowIfNull(type);
        if (type != typeof(string) && type != typeof(char) && type != typeof(bool)
            && type != typeof(byte) && type != typeof(sbyte) && type != typeof(short) && type != typeof(ushort)
            && type != typeof(int) && type != typeof(uint) && type != typeof(long) && type != typeof(ulong)
            && type != typeof(decimal) && type != typeof(double) && type != typeof(float)
            && type != typeof(Guid) && type != typeof(DateOnly) && type != typeof(TimeOnly)
            && type != typeof(DateTime) && type != typeof(DateTimeOffset) && type != typeof(TimeSpan)
            && !(type == typeof(object) && value is null))
            throw new ArgumentException($"Unsupported scalar type '{type}'.", nameof(type));
        if (value is not null && value.GetType() != type)
            throw new ArgumentException("Literal value must match the declared type.", nameof(value));
        Type = type;
        Value = value;
    }

    public static Literal From(object? value) => new(value?.GetType() ?? typeof(object), value);
}

public sealed record Parameter(string Name) : Expression
{
    public string Name { get; } = Guard.Name(Name);
}

public sealed record Function
{
    public string Name { get; }
    public string? Provider { get; }

    private Function(string name, string? provider = null) => (Name, Provider) = (name, provider);

    public static Function Upper { get; } = new(nameof(Upper));
    public static Function Lower { get; } = new(nameof(Lower));
    public static Function Trim { get; } = new(nameof(Trim));
    public static Function Length { get; } = new(nameof(Length));

    public static Function ForProvider(string provider, string name)
        => new(Guard.Name(name), Guard.Name(provider));
}

public sealed record Call : Expression
{
    public Function Function { get; }
    public IReadOnlyList<Expression> Arguments { get; }

    public Call(Function function, params Expression[] arguments)
    {
        Function = function ?? throw new ArgumentNullException(nameof(function));
        Arguments = new Nodes<Expression>(arguments, allowEmpty: true);
        if (function.Provider is null && Arguments.Count != 1)
            throw new ArgumentException($"{function.Name} requires one argument.", nameof(arguments));
    }
}
