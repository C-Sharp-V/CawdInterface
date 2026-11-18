namespace CSharpV.Cawd.Interface.Test;

using System;
using System.Collections.Immutable;
using NUnit.Framework;

[TestFixture]
internal class ValueEqualityTest
{
    private const string Key = "Key";
    private const string Value = "Value";

    [Test]
    public void TestArrayHashCode()
    {
        ImmutableArray<string> First = [Key, Value];
        ImmutableArray<string> Second = [Key, Value];
        ImmutableArray<string> Reversed = [Value, Key];

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(ValueEquality.GetHashCode(First), Is.EqualTo(ValueEquality.GetHashCode(Second)));
        Assert.That(ValueEquality.GetHashCode(First), Is.Not.EqualTo(ValueEquality.GetHashCode(Reversed)));
    }

    [Test]
    public void TestArrayHashCodeWithNullElement()
    {
        string NullString = Sample.CreateNull<string>();
        ImmutableArray<string> First = [Key, NullString];
        ImmutableArray<string> Second = [Key, NullString];

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(ValueEquality.AreEqual(First, Second), Is.True);
        Assert.That(ValueEquality.GetHashCode(First), Is.EqualTo(ValueEquality.GetHashCode(Second)));
    }

    [Test]
    public void TestDictionaryHashCode()
    {
        ImmutableDictionary<string, string> First = ImmutableDictionary<string, string>.Empty.Add(Key, Value).Add(Value, Key);
        ImmutableDictionary<string, string> Second = ImmutableDictionary<string, string>.Empty.Add(Value, Key).Add(Key, Value);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(ValueEquality.AreEqual(First, Second), Is.True);
        Assert.That(ValueEquality.GetHashCode(First), Is.EqualTo(ValueEquality.GetHashCode(Second)));
    }

    [Test]
    public void TestDictionaryHashCodeWithNullValue()
    {
        string NullString = Sample.CreateNull<string>();
        ImmutableDictionary<string, string> First = ImmutableDictionary<string, string>.Empty.Add(Key, NullString);
        ImmutableDictionary<string, string> Second = ImmutableDictionary<string, string>.Empty.Add(Key, NullString);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(ValueEquality.AreEqual(First, Second), Is.True);
        Assert.That(ValueEquality.GetHashCode(First), Is.EqualTo(ValueEquality.GetHashCode(Second)));
    }

    [Test]
    public void TestStringHashCode()
    {
        string NullString = Sample.CreateNull<string>();

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(ValueEquality.GetHashCode(Key), Is.EqualTo(StringComparer.Ordinal.GetHashCode(Key)));
        Assert.That(ValueEquality.GetHashCode(NullString), Is.Zero);
    }

    [Test]
    public void TestByteArrayHashCode()
    {
        byte[] First = [1, 2];
        byte[] Second = [1, 2];
        byte[] Other = [1, 3];

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(ValueEquality.GetHashCode(First), Is.EqualTo(ValueEquality.GetHashCode(Second)));
        Assert.That(ValueEquality.GetHashCode(First), Is.Not.EqualTo(ValueEquality.GetHashCode(Other)));
    }

    [Test]
    public void TestDictionaryHashCodeDependsOnValues()
    {
        ImmutableDictionary<string, int> First = ImmutableDictionary<string, int>.Empty.Add(Key, 1);
        ImmutableDictionary<string, int> Other = ImmutableDictionary<string, int>.Empty.Add(Key, 2);

        Assert.That(ValueEquality.GetHashCode(First), Is.Not.EqualTo(ValueEquality.GetHashCode(Other)));
    }

    [Test]
    public void TestDictionaryHashCodeValue()
    {
        const int EntryValue = 5;

        ImmutableDictionary<string, int> Dictionary = ImmutableDictionary<string, int>.Empty.Add(Key, EntryValue);
        int Expected = unchecked(1 + ValueEquality.Combine(StringComparer.Ordinal.GetHashCode(Key), EntryValue));

        // The count, plus the combined hash codes of each pair.
        Assert.That(ValueEquality.GetHashCode(Dictionary), Is.EqualTo(Expected));
    }

    [Test]
    public void TestCombine()
    {
        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(ValueEquality.Combine(), Is.EqualTo(17));
        Assert.That(ValueEquality.Combine(1, 2), Is.EqualTo((((17 * 31) + 1) * 31) + 2));
    }
}
