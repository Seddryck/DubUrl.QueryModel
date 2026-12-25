// Path, pattern and window semantics adapted from DubUrl.Core SqlPredicate (Apache-2.0).
using System.Text.RegularExpressions;

namespace DubUrl.QueryModel;

public sealed record NullSafeEquals(Expression Left, Expression Right) : Predicate
{
    public Expression Left { get; } = Left ?? throw new ArgumentNullException(nameof(Left));
    public Expression Right { get; } = Right ?? throw new ArgumentNullException(nameof(Right));
}

public sealed record JsonPathExists : Predicate
{
    private static readonly Regex SimplePath = new(
        @"\A\$(?:\.[A-Za-z_][A-Za-z_0-9]*|\[(?:0|[1-9][0-9]*)\])*\z", RegexOptions.NonBacktracking);

    public Expression Operand { get; }
    public string Path { get; }

    public JsonPathExists(Expression operand, string path)
    {
        Operand = operand ?? throw new ArgumentNullException(nameof(operand));
        ArgumentNullException.ThrowIfNull(path);
        if (!SimplePath.IsMatch(path))
            throw new ArgumentException("Expected a JSON path with a root, simple properties, and nonnegative array indexes.", nameof(path));
        Path = path;
    }
}

public sealed record LikeIgnoreCase : Predicate
{
    public Expression Operand { get; }
    public string? Pattern { get; }

    public LikeIgnoreCase(Expression operand, string? pattern)
    {
        Operand = operand ?? throw new ArgumentNullException(nameof(operand));
        Pattern = pattern;
        if (pattern is null)
            return;
        for (var index = 0; index < pattern.Length; index++)
        {
            if (pattern[index] == '!' &&
                (++index == pattern.Length || pattern[index] is not ('!' or '%' or '_')))
                throw new ArgumentException("The ! escape must precede !, %, or _.", nameof(pattern));
        }
    }
}

public enum TimeUnit { Seconds, Minutes, Hours, Days, Months, Years }

/// <summary>UTC interval [Start, AsOf). Months and years clamp to the last calendar day.</summary>
public sealed record WithinLast : Predicate
{
    public Expression Operand { get; }
    public int Amount { get; }
    public TimeUnit Unit { get; }
    public DateTimeOffset Start { get; }
    public DateTimeOffset AsOf { get; }

    public WithinLast(Expression operand, int amount, TimeUnit unit, DateTimeOffset asOf)
    {
        Operand = operand ?? throw new ArgumentNullException(nameof(operand));
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        Amount = amount;
        Unit = Guard.Defined(unit);
        AsOf = asOf.ToUniversalTime();
        try
        {
            Start = unit switch
            {
                TimeUnit.Seconds => AsOf.AddTicks(-amount * TimeSpan.TicksPerSecond),
                TimeUnit.Minutes => AsOf.AddTicks(-amount * TimeSpan.TicksPerMinute),
                TimeUnit.Hours => AsOf.AddTicks(checked(-amount * TimeSpan.TicksPerHour)),
                TimeUnit.Days => AsOf.AddDays(-amount),
                TimeUnit.Months => AsOf.AddMonths(-amount),
                TimeUnit.Years => AsOf.AddYears(-amount),
                _ => throw new ArgumentOutOfRangeException(nameof(unit))
            };
        }
        catch (Exception ex) when (ex is OverflowException or ArgumentOutOfRangeException)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "The start precedes the minimum timestamp.");
        }
    }
}
