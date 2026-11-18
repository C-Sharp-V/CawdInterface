namespace CSharpV.Cawd.Interface;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

/// <summary>
/// Compares the collection members of records by value, and computes hash codes consistent with this comparison.
/// </summary>
internal static class ValueEquality
{
    /// <summary>
    /// Indicates whether two arrays contain equal elements, in the same order.
    /// </summary>
    /// <typeparam name="T">The type of the elements.</typeparam>
    /// <param name="first">The first array.</param>
    /// <param name="second">The second array.</param>
    /// <returns><see langword="true"/> if the arrays contain equal elements; otherwise, <see langword="false"/>.</returns>
    public static bool AreEqual<T>(ImmutableArray<T> first, ImmutableArray<T> second)
        => first.SequenceEqual(second);

    /// <summary>
    /// Indicates whether two arrays of bytes contain equal elements, in the same order.
    /// </summary>
    /// <param name="first">The first array.</param>
    /// <param name="second">The second array.</param>
    /// <returns><see langword="true"/> if the arrays contain equal elements; otherwise, <see langword="false"/>.</returns>
    public static bool AreEqual(byte[] first, byte[] second)
        => first.AsSpan().SequenceEqual(second);

    /// <summary>
    /// Indicates whether two dictionaries contain the same key-value pairs.
    /// </summary>
    /// <typeparam name="TValue">The type of the values.</typeparam>
    /// <param name="first">The first dictionary.</param>
    /// <param name="second">The second dictionary.</param>
    /// <returns><see langword="true"/> if the dictionaries contain the same key-value pairs; otherwise, <see langword="false"/>.</returns>
    public static bool AreEqual<TValue>(ImmutableDictionary<string, TValue> first, ImmutableDictionary<string, TValue> second)
    {
        if (first.Count != second.Count)
            return false;

        foreach (KeyValuePair<string, TValue> Entry in first)
            if (!second.TryGetValue(Entry.Key, out TValue? OtherValue) || !EqualityComparer<TValue>.Default.Equals(Entry.Value, OtherValue))
                return false;

        return true;
    }

    /// <summary>
    /// Gets the hash code of a string, which can be <see langword="null"/>.
    /// </summary>
    /// <param name="text">The string.</param>
    /// <returns>The hash code.</returns>
    public static int GetHashCode(string? text)
        => text is null ? 0 : StringComparer.Ordinal.GetHashCode(text);

    /// <summary>
    /// Gets the hash code of an array, consistent with <see cref="AreEqual{T}(ImmutableArray{T}, ImmutableArray{T})"/>.
    /// </summary>
    /// <typeparam name="T">The type of the elements.</typeparam>
    /// <param name="items">The array.</param>
    /// <returns>The hash code.</returns>
    public static int GetHashCode<T>(ImmutableArray<T> items)
    {
        int Hash = items.Length;

        foreach (T Item in items)
            Hash = Combine(Hash, Item is null ? 0 : Item.GetHashCode());

        return Hash;
    }

    /// <summary>
    /// Gets the hash code of an array of bytes, consistent with <see cref="AreEqual(byte[], byte[])"/>.
    /// </summary>
    /// <param name="bytes">The array.</param>
    /// <returns>The hash code.</returns>
    public static int GetHashCode(byte[] bytes)
    {
        int Hash = bytes.Length;

        foreach (byte Item in bytes)
            Hash = Combine(Hash, Item);

        return Hash;
    }

    /// <summary>
    /// Gets the hash code of a dictionary, consistent with <see cref="AreEqual{TValue}(ImmutableDictionary{string, TValue}, ImmutableDictionary{string, TValue})"/>.
    /// </summary>
    /// <typeparam name="TValue">The type of the values.</typeparam>
    /// <param name="items">The dictionary.</param>
    /// <returns>The hash code.</returns>
    public static int GetHashCode<TValue>(ImmutableDictionary<string, TValue> items)
    {
        int Hash = items.Count;

        // The pairs are combined with an addition, so that the result doesn't depend on their order.
        foreach (KeyValuePair<string, TValue> Entry in items)
            Hash = unchecked(Hash + Combine(GetHashCode(Entry.Key), Entry.Value is null ? 0 : Entry.Value.GetHashCode()));

        return Hash;
    }

    /// <summary>
    /// Combines hash codes.
    /// </summary>
    /// <param name="hashes">The hash codes to combine.</param>
    /// <returns>The combined hash code.</returns>
    public static int Combine(params ReadOnlySpan<int> hashes)
    {
        int Hash = 17;

        foreach (int Item in hashes)
            Hash = unchecked((Hash * 31) + Item);

        return Hash;
    }
}
