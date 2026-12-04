namespace CSharpV.Cawd.Interface.Test;

using System;
using NUnit.Framework;

[TestFixture]
internal class BufferBlockTest
{
    [Test]
    public void TestDefault()
    {
        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(BufferBlock.Default.MajorVersion, Is.EqualTo(1));
        Assert.That(BufferBlock.Default.MinorVersion, Is.EqualTo(1));
        Assert.That(BufferBlock.Default.CompilationId, Is.Zero);
        Assert.That(BufferBlock.Default.Data, Is.Empty);
        Assert.That(BufferBlock.Default.IsSupported, Is.True);
    }

    [TestCase(1, 0, true)]
    [TestCase(1, 1, true)]
    [TestCase(1, 2, false)]
    [TestCase(1, -1, false)]
    [TestCase(0, 0, false)]
    [TestCase(2, 0, false)]
    public void TestIsSupported(int majorVersion, int minorVersion, bool expected)
    {
        BufferBlock BufferBlock = new() { MajorVersion = majorVersion, MinorVersion = minorVersion };

        Assert.That(BufferBlock.IsSupported, Is.EqualTo(expected));
    }
}
