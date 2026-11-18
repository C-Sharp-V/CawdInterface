namespace CSharpV.Cawd.Interface;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text;

/// <summary>
/// Writes serialized data as a sequence of fields. A field is a tag followed by a length-prefixed block, so that a reader can skip the fields it doesn't know.
/// </summary>
internal sealed class ByteWriter
{
    private const int LengthSize = 4;

    private readonly List<byte> Bytes = [];

    /// <summary>
    /// Gets the bytes written so far.
    /// </summary>
    /// <returns>A new array with the bytes written so far.</returns>
    public byte[] ToArray() => [.. Bytes];

    /// <summary>
    /// Writes a 32-bit integer in little-endian order.
    /// </summary>
    /// <param name="value">The value to write.</param>
    public void WriteInt32(int value)
    {
        for (int i = 0; i < 4; i++)
        {
            // Stryker disable once Bitwise : the result is cast to a byte, so >> and >>> give the same low 8 bits.
            Bytes.Add((byte)(value >> (i * 8)));
        }
    }

    /// <summary>
    /// Writes a field that contains a 32-bit integer.
    /// </summary>
    /// <param name="tag">The tag of the field.</param>
    /// <param name="value">The value to write.</param>
    public void WriteInt32Field(int tag, int value)
        => WriteField(tag, writer => writer.WriteInt32(value));

    /// <summary>
    /// Writes a field that contains a 64-bit integer, in little-endian order.
    /// </summary>
    /// <param name="tag">The tag of the field.</param>
    /// <param name="value">The value to write.</param>
    public void WriteInt64Field(int tag, long value)
        => WriteField(tag, writer => writer.WriteInt64(value));

    /// <summary>
    /// Writes a field that contains a boolean.
    /// </summary>
    /// <param name="tag">The tag of the field.</param>
    /// <param name="value">The value to write.</param>
    public void WriteBooleanField(int tag, bool value)
        => WriteField(tag, writer => writer.Bytes.Add(value ? (byte)1 : (byte)0));

    /// <summary>
    /// Writes a field that contains a string encoded with UTF-8.
    /// </summary>
    /// <param name="tag">The tag of the field.</param>
    /// <param name="value">The value to write.</param>
    public void WriteStringField(int tag, string value)
        => WriteField(tag, writer => writer.WriteString(value));

    /// <summary>
    /// Writes a field that contains an array of bytes.
    /// </summary>
    /// <param name="tag">The tag of the field.</param>
    /// <param name="value">The value to write.</param>
    public void WriteBytesField(int tag, byte[] value)
        => WriteField(tag, writer => writer.Bytes.AddRange(value));

    /// <summary>
    /// Writes a field that contains an object, written as a sequence of fields.
    /// </summary>
    /// <typeparam name="T">The type of the object.</typeparam>
    /// <param name="tag">The tag of the field.</param>
    /// <param name="value">The object to write.</param>
    /// <param name="writeFields">The method that writes the fields of the object.</param>
    public void WriteObjectField<T>(int tag, T value, Action<ByteWriter, T> writeFields)
        => WriteField(tag, writer => writeFields(writer, value));

    /// <summary>
    /// Writes a field that contains an array, as a sequence of length-prefixed blocks, one per element.
    /// </summary>
    /// <typeparam name="T">The type of the elements.</typeparam>
    /// <param name="tag">The tag of the field.</param>
    /// <param name="items">The elements to write.</param>
    /// <param name="writeItem">The method that writes the content of an element.</param>
    public void WriteArrayField<T>(int tag, ImmutableArray<T> items, Action<ByteWriter, T> writeItem)
        => WriteField(tag, writer =>
        {
            foreach (T Item in items)
                writer.WriteBlock(itemWriter => writeItem(itemWriter, Item));
        });

    /// <summary>
    /// Writes a field that contains an array of strings.
    /// </summary>
    /// <param name="tag">The tag of the field.</param>
    /// <param name="items">The strings to write.</param>
    public void WriteStringArrayField(int tag, ImmutableArray<string> items)
        => WriteArrayField(tag, items, (writer, item) => writer.WriteString(item));

    private void WriteInt64(long value)
    {
        for (int i = 0; i < 8; i++)
        {
            // Stryker disable once Bitwise : the result is cast to a byte, so >> and >>> give the same low 8 bits.
            Bytes.Add((byte)(value >> (i * 8)));
        }
    }

    private void WriteString(string value)
        => Bytes.AddRange(Encoding.UTF8.GetBytes(value));

    private void WriteField(int tag, Action<ByteWriter> writeContent)
    {
        WriteInt32(tag);
        WriteBlock(writeContent);
    }

    private void WriteBlock(Action<ByteWriter> writeContent)
    {
        int LengthPosition = Bytes.Count;
        WriteInt32(0);

        writeContent(this);

        int Length = Bytes.Count - LengthPosition - LengthSize;

        for (int i = 0; i < LengthSize; i++)
        {
            // Stryker disable once Bitwise : the result is cast to a byte, so >> and >>> give the same low 8 bits.
            Bytes[LengthPosition + i] = (byte)(Length >> (i * 8));
        }
    }
}
