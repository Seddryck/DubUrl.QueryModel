namespace DubUrl.QueryModel;

public enum ArithmeticOperator { Add, Subtract, Multiply, Divide }

/// <summary>Null propagates. Division is fractional and returns null for a zero divisor.</summary>
public sealed record Arithmetic(Expression Left, ArithmeticOperator Operator, Expression Right) : Expression
{
    public Expression Left { get; } = Left ?? throw new ArgumentNullException(nameof(Left));
    public ArithmeticOperator Operator { get; } = Guard.Defined(Operator);
    public Expression Right { get; } = Right ?? throw new ArgumentNullException(nameof(Right));
}

/// <summary>Choose WhenTrue only for a true test. False and unknown select Otherwise.</summary>
public sealed record Conditional(Predicate Test, Expression WhenTrue, Expression Otherwise) : Expression
{
    public Predicate Test { get; } = Test ?? throw new ArgumentNullException(nameof(Test));
    public Expression WhenTrue { get; } = WhenTrue ?? throw new ArgumentNullException(nameof(WhenTrue));
    public Expression Otherwise { get; } = Otherwise ?? throw new ArgumentNullException(nameof(Otherwise));
}

public enum TextMatchOperator { StartsWith, EndsWith, Contains }
public enum TextComparison { CaseSensitive, IgnoreCase }

/// <summary>Literal substring matching. Null yields unknown. An empty search matches every non-null text.</summary>
public sealed record TextMatch(
    Expression Operand, TextMatchOperator Operator, Expression Search,
    TextComparison Comparison = TextComparison.CaseSensitive) : Predicate
{
    public Expression Operand { get; } = Operand ?? throw new ArgumentNullException(nameof(Operand));
    public TextMatchOperator Operator { get; } = Guard.Defined(Operator);
    public Expression Search { get; } = Search switch
    {
        null => throw new ArgumentNullException(nameof(Search)),
        Literal { Value: not null and not string } => throw new ArgumentException("Expected a text search value.", nameof(Search)),
        _ => Search,
    };
    public TextComparison Comparison { get; } = Guard.Defined(Comparison);
}

public enum ScalarType { Integer, Decimal, Boolean, Text, Date, Time, DateTime, DateTimeOffset }
public enum DatePart { Year, Month, Day, Hour, Minute, Second }

/// <summary>Numeric calendar or clock component. Seconds exclude fractions. Offset values use their own local clock.</summary>
public sealed record Extract : Expression
{
    public Expression Operand { get; }
    public DatePart Part { get; }
    public ScalarType Source { get; }

    public Extract(Expression operand, DatePart part, ScalarType source = ScalarType.DateTime)
    {
        Operand = operand ?? throw new ArgumentNullException(nameof(operand));
        Part = Guard.Defined(part);
        Source = Guard.Defined(source);
        var calendar = part is DatePart.Year or DatePart.Month or DatePart.Day;
        if (source is not (ScalarType.DateTime or ScalarType.DateTimeOffset)
            && source != (calendar ? ScalarType.Date : ScalarType.Time))
            throw new ArgumentException($"Cannot extract {part} from {source}.", nameof(source));
    }
}

/// <summary>Explicit conversion. Null input and invalid or out-of-range values return null.</summary>
public sealed record ScalarConversion : Expression
{
    public Expression Operand { get; }
    public ScalarType Source { get; }
    public ScalarType Target { get; }

    public ScalarConversion(Expression operand, ScalarType source, ScalarType target)
    {
        Operand = operand ?? throw new ArgumentNullException(nameof(operand));
        Source = Guard.Defined(source);
        Target = Guard.Defined(target);
        if (!Supports(source, target))
            throw new ArgumentException($"Unsupported conversion from {source} to {target}.", nameof(target));
    }

    /// <summary>A renderer may support a subset and must reject unsupported pairs before execution.</summary>
    public static bool Supports(ScalarType source, ScalarType target) => (source, target) switch
    {
        (ScalarType.Text, ScalarType.Integer or ScalarType.Decimal or ScalarType.Boolean
            or ScalarType.Date or ScalarType.Time or ScalarType.DateTime) => true,
        (ScalarType.Integer, ScalarType.Decimal or ScalarType.Text or ScalarType.Boolean) => true,
        (ScalarType.Decimal, ScalarType.Integer or ScalarType.Boolean) => true,
        (ScalarType.Boolean, ScalarType.Integer or ScalarType.Text) => true,
        (ScalarType.DateTime, ScalarType.Date or ScalarType.Time) => true,
        _ => false,
    };
}
