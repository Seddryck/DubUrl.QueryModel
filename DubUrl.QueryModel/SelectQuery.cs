namespace DubUrl.QueryModel;

public sealed record ObjectName(string Name, string? Schema = null, string? Database = null, string? Catalog = null)
{
    public string Name { get; } = Guard.Name(Name);
    public string? Schema { get; } = Guard.Optional(Schema);
    public string? Database { get; } = Guard.Optional(Database);
    public string? Catalog { get; } = Guard.Optional(Catalog);
}

public sealed record NamedSource(ObjectName Identity, string? Alias = null)
{
    public ObjectName Identity { get; } = Identity ?? throw new ArgumentNullException(nameof(Identity));
    public string? Alias { get; } = Guard.Optional(Alias);
}

public sealed record Projection(Expression Expression, string? Alias = null)
{
    public Expression Expression { get; } = Expression ?? throw new ArgumentNullException(nameof(Expression));
    public string? Alias { get; } = Guard.Optional(Alias);
}

public sealed record SelectQuery
{
    public NamedSource Source { get; }
    public IReadOnlyList<Projection> Projections { get; }
    public Predicate? Filter { get; }

    public SelectQuery(NamedSource source, IEnumerable<Projection> projections, Predicate? filter = null)
    {
        Source = source ?? throw new ArgumentNullException(nameof(source));
        Projections = new Nodes<Projection>(projections);
        Filter = filter;
    }
}
