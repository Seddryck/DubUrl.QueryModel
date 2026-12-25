namespace DubUrl.QueryModel;

public enum NullMembership { SqlThreeValuedLogic, MatchNull }
public enum RegexNulls { AllowNull, RejectNull }

public sealed record Membership : Predicate
{
    public Expression Operand { get; }
    public IReadOnlyList<Literal> Values { get; }
    public NullMembership NullBehavior { get; }

    public Membership(Expression operand, IEnumerable<Literal> values,
        NullMembership nullBehavior = NullMembership.SqlThreeValuedLogic)
    {
        Operand = operand ?? throw new ArgumentNullException(nameof(operand));
        Values = new Nodes<Literal>(values);
        NullBehavior = Guard.Defined(nullBehavior);
        if (Values.Any(item => item.Value is null) && nullBehavior != NullMembership.MatchNull)
            throw new ArgumentException("Null values require explicit MatchNull semantics.", nameof(values));
        if (Values.Select(item => item.Type).Where(type => type != typeof(object)).Distinct().Skip(1).Any())
            throw new ArgumentException("Membership values must have compatible types.", nameof(values));
    }
}

public sealed record RegexMatch(Expression Operand, string Pattern, RegexNulls NullBehavior = RegexNulls.AllowNull) : Predicate
{
    public Expression Operand { get; } = Operand ?? throw new ArgumentNullException(nameof(Operand));
    public string Pattern { get; } = Pattern ?? throw new ArgumentNullException(nameof(Pattern));
    public RegexNulls NullBehavior { get; } = Guard.Defined(NullBehavior);
}
