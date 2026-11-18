namespace CSharpV.Cawd.Interface.Test;

using System;
using NUnit.Framework;

[TestFixture]
internal class ConstantsTest
{
    [Test]
    public void TestValues()
    {
        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Constants.PipeSize, Is.EqualTo(100000));
        Assert.That(Constants.MaxPipeCount, Is.EqualTo(16384));
        Assert.That(Constants.DefaultPipeCount, Is.EqualTo(16));
        Assert.That(Constants.BusyInterval, Is.EqualTo(1.0));
        Assert.That(Constants.FrameHeaderSize, Is.EqualTo(4));
    }
}
