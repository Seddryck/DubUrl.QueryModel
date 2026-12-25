namespace DubUrl.QueryModel;

/// <summary>A Boolean expression. Comparisons may produce unknown until explicitly tested.</summary>
public abstract record Predicate : Expression
{
    private protected Predicate() { }
}

public enum ComparisonOperator { Equal, NotEqual, LessThan, GreaterThan, LessThanOrEqual, GreaterThanOrEqual }
public enum LogicalOperator { And, Or }
public enum NullOperator { IsNull, IsNotNull }

public sealed record Comparison(Expression Left, ComparisonOperator Operator, Expression Right) : Predicate
{
    public Expression Left { get; } = Left ?? throw new ArgumentNullException(nameof(Left));
    public ComparisonOperator Operator { get; } = Guard.Defined(Operator);
    public Expression Right { get; } = Right ?? throw new ArgumentNullException(nameof(Right));
}

public sealed record Logical(Predicate Left, LogicalOperator Operator, Predicate Right) : Predicate
{
    public Predicate Left { get; } = Left ?? throw new ArgumentNullException(nameof(Left));
    public LogicalOperator Operator { get; } = Guard.Defined(Operator);
    public Predicate Right { get; } = Right ?? throw new ArgumentNullException(nameof(Right));
}

public sealed record Not(Predicate Operand) : Predicate
{
    public Predicate Operand { get; } = Operand ?? throw new ArgumentNullException(nameof(Operand));
}

/// <summary>True only for true. Both false and unknown produce false.</summary>
public sealed record IsTrue(Predicate Operand) : Predicate
{
    public Predicate Operand { get; } = Operand ?? throw new ArgumentNullException(nameof(Operand));
}

public sealed record NullTest(Expression Operand, NullOperator Operator = NullOperator.IsNull) : Predicate
{
    public Expression Operand { get; } = Operand ?? throw new ArgumentNullException(nameof(Operand));
    public NullOperator Operator { get; } = Guard.Defined(Operator);
}
