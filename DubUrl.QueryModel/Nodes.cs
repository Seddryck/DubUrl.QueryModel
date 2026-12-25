using System.Collections;
using System.Runtime.CompilerServices;

namespace DubUrl.QueryModel;

internal static class Guard
{
    internal static string Name(string value, [CallerArgumentExpression(nameof(value))] string? parameter = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, parameter);
        return value;
    }

    internal static string? Optional(string? value, [CallerArgumentExpression(nameof(value))] string? parameter = null)
        => value is null ? null : Name(value, parameter);

    internal static T Defined<T>(T value, [CallerArgumentExpression(nameof(value))] string? parameter = null)
        where T : struct, Enum
        => Enum.IsDefined(value) ? value : throw new ArgumentOutOfRangeException(parameter);
}

// Keep the backing array private even to callers casting to mutable collection interfaces.
internal sealed class Nodes<T> : IReadOnlyList<T> where T : class
{
    private readonly T[] _items;

    internal Nodes(IEnumerable<T> items, bool allowEmpty = false)
    {
        ArgumentNullException.ThrowIfNull(items);
        _items = items.ToArray();
        if (!allowEmpty && _items.Length == 0)
            throw new ArgumentException("Expected at least one entry.", nameof(items));
        if (_items.Any(item => item is null))
            throw new ArgumentException("Null entries are invalid.", nameof(items));
    }

    public int Count => _items.Length;
    public T this[int index] => _items[index];
    public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)_items).GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    public override bool Equals(object? obj) => obj is Nodes<T> other && _items.SequenceEqual(other._items);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var item in _items)
            hash.Add(item);
        return hash.ToHashCode();
    }
}
