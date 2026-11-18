namespace CSharpV.Cawd.Interface.Test;

using NUnit.Framework;

[TestFixture]
internal class ByteWriterTest
{
    [Test]
    public void TestWriteInt32Field()
    {
        ByteWriter Writer = new();
        Writer.WriteInt32Field(1, 0x01020304);

        // The tag, the length of the content, then exactly 4 bytes in little-endian order.
        Assert.That(Writer.ToArray(), Is.EqualTo(new byte[] { 1, 0, 0, 0, 4, 0, 0, 0, 0x04, 0x03, 0x02, 0x01 }));
    }

    [Test]
    public void TestWriteNegativeInt32Field()
    {
        ByteWriter Writer = new();
        Writer.WriteInt32Field(1, -2);

        Assert.That(Writer.ToArray(), Is.EqualTo(new byte[] { 1, 0, 0, 0, 4, 0, 0, 0, 0xFE, 0xFF, 0xFF, 0xFF }));
    }

    [Test]
    public void TestWriteInt64Field()
    {
        ByteWriter Writer = new();
        Writer.WriteInt64Field(2, 0x0102030405060708);

        // The tag, the length of the content, then exactly 8 bytes in little-endian order.
        Assert.That(Writer.ToArray(), Is.EqualTo(new byte[] { 2, 0, 0, 0, 8, 0, 0, 0, 0x08, 0x07, 0x06, 0x05, 0x04, 0x03, 0x02, 0x01 }));
    }

    [Test]
    public void TestWriteNegativeInt64Field()
    {
        ByteWriter Writer = new();
        Writer.WriteInt64Field(2, -2);

        Assert.That(Writer.ToArray(), Is.EqualTo(new byte[] { 2, 0, 0, 0, 8, 0, 0, 0, 0xFE, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF }));
    }

    [Test]
    public void TestWriteBooleanField()
    {
        ByteWriter Writer = new();
        Writer.WriteBooleanField(3, value: true);
        Writer.WriteBooleanField(3, value: false);

        Assert.That(Writer.ToArray(), Is.EqualTo(new byte[] { 3, 0, 0, 0, 1, 0, 0, 0, 1, 3, 0, 0, 0, 1, 0, 0, 0, 0 }));
    }
}
