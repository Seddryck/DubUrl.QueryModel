namespace DubUrl.QueryModel;

public sealed record MdxMember : Expression
{
    public IReadOnlyList<string> Segments { get; }

    public MdxMember(IEnumerable<string> segments)
    {
        Segments = new Nodes<string>(segments);
        if (Segments.Any(string.IsNullOrEmpty))
            throw new ArgumentException("Member segments cannot be empty.", nameof(segments));
    }
}

public sealed record DaxColumn(string Table, string Name) : Expression
{
    public string Table { get; } = Guard.Name(Table);
    public string Name { get; } = Guard.Name(Name);
}

public sealed record DaxMeasure(string Name, string? Table = null) : Expression
{
    public string Name { get; } = Guard.Name(Name);
    public string? Table { get; } = Guard.Optional(Table);
}
