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
        Assert.That(Constants.RequestHeaderSize, Is.EqualTo(20));
        Assert.That(Constants.MaxFrameSize, Is.EqualTo(2147483591));
        Assert.That(Array.MaxLength, Is.EqualTo(Constants.MaxFrameSize));
        Assert.That(Constants.TransferTimeout, Is.EqualTo(10.0));
    }
}
