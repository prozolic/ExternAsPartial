using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace ExternAsPartial.Generator.Models;

internal readonly struct EquatableArray<T>(ImmutableArray<T> array) : IEquatable<EquatableArray<T>>, IReadOnlyList<T>
    where T : IEquatable<T>
{
    private readonly ImmutableArray<T> array = array;

    public int Count => array.IsDefault ? 0 : array.Length;

    public T this[int index] => array[index];

    public bool Equals(EquatableArray<T> other)
    {
        var left = array.IsDefault ? [] : array;
        var right = other.array.IsDefault ? [] : other.array;
        return left.AsSpan().SequenceEqual(right.AsSpan());
    }

    public override bool Equals(object? obj)
    {
        return obj is EquatableArray<T> other && Equals(other);
    }

    public override int GetHashCode()
    {
        if (array.IsDefault)
        {
            return 0;
        }

        var hash = 17;
        foreach (var item in array)
        {
            hash = unchecked((hash * 31) + item.GetHashCode());
        }
        return hash;
    }

    public ImmutableArray<T>.Enumerator GetEnumerator()
    {
        return (array.IsDefault ? [] : array).GetEnumerator();
    }

    IEnumerator<T> IEnumerable<T>.GetEnumerator()
    {
        return ((IEnumerable<T>)(array.IsDefault ? [] : array)).GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return ((IEnumerable<T>)this).GetEnumerator();
    }

    public static bool operator ==(EquatableArray<T> left, EquatableArray<T> right) => left.Equals(right);

    public static bool operator !=(EquatableArray<T> left, EquatableArray<T> right) => !left.Equals(right);
}
