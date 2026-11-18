namespace CSharpV.Cawd.Interface;

using System;
using System.Collections.Immutable;
using System.IO;
using System.Text;

/// <summary>
/// Reads the data written by <see cref="ByteWriter"/>, within a range of an array of bytes.
/// </summary>
/// <param name="data">The array of bytes.</param>
/// <param name="start">The position of the first byte to read.</param>
/// <param name="end">The position that follows the last byte to read.</param>
internal sealed class ByteReader(byte[] data, int start, int end)
{
    private int Position = start;

    /// <summary>
    /// Initializes a new instance of the <see cref="ByteReader"/> class that reads a whole array.
    /// </summary>
    /// <param name="data">The array of bytes.</param>
    public ByteReader(byte[] data)
        : this(data, 0, data.Length)
    {
    }

    /// <summary>
    /// Reads a 32-bit integer in little-endian order.
    /// </summary>
    /// <returns>The value read.</returns>
    /// <exception cref="InvalidDataException">There are not enough bytes left to read.</exception>
    public int ReadInt32()
        => LittleEndian.ReadInt32(data, Advance(4));

    /// <summary>
    /// Reads a 64-bit integer in little-endian order.
    /// </summary>
    /// <returns>The value read.</returns>
    /// <exception cref="InvalidDataException">There are not enough bytes left to read.</exception>
    public long ReadInt64()
        => LittleEndian.ReadInt64(data, Advance(8));

    /// <summary>
    /// Reads a boolean.
    /// </summary>
    /// <returns>The value read.</returns>
    /// <exception cref="InvalidDataException">There are not enough bytes left to read.</exception>
    public bool ReadBoolean()
        => data[Advance(1)] != 0;

    /// <summary>
    /// Reads all the bytes left as a string encoded with UTF-8.
    /// </summary>
    /// <returns>The string read.</returns>
    public string ReadString()
    {
        string Result = Encoding.UTF8.GetString(data, Position, end - Position);
        Position = end;

        return Result;
    }

    /// <summary>
    /// Reads all the bytes left.
    /// </summary>
    /// <returns>A new array with the bytes read.</returns>
    public byte[] ReadBytes()
    {
        byte[] Result = new byte[end - Position];
        Array.Copy(data, Position, Result, 0, Result.Length);
        Position = end;

        return Result;
    }

    /// <summary>
    /// Reads the fields of an object until all the bytes have been read, starting from a default value and updating it with each field.
    /// </summary>
    /// <typeparam name="T">The type of the object.</typeparam>
    /// <param name="defaultValue">The default value of the object.</param>
    /// <param name="readField">The method that reads the content of a field, given the object read so far and the tag of the field, and returns the updated object. It returns the object unchanged for a tag it doesn't know.</param>
    /// <returns>The object read.</returns>
    /// <exception cref="InvalidDataException">A field is invalid.</exception>
    public T ReadObject<T>(T defaultValue, Func<T, int, ByteReader, T> readField)
    {
        T Result = defaultValue;

        while (Position < end)
        {
            int Tag = ReadInt32();
            ByteReader FieldReader = ReadBlock();
            Result = readField(Result, Tag, FieldReader);
        }

        return Result;
    }

    /// <summary>
    /// Reads the elements of an array until all the bytes have been read.
    /// </summary>
    /// <typeparam name="T">The type of the elements.</typeparam>
    /// <param name="readItem">The method that reads the content of an element.</param>
    /// <returns>The elements read.</returns>
    /// <exception cref="InvalidDataException">An element is invalid.</exception>
    public ImmutableArray<T> ReadArray<T>(Func<ByteReader, T> readItem)
    {
        ImmutableArray<T>.Builder Builder = ImmutableArray.CreateBuilder<T>();

        while (Position < end)
            Builder.Add(readItem(ReadBlock()));

        return Builder.ToImmutable();
    }

    /// <summary>
    /// Reads an array of strings until all the bytes have been read.
    /// </summary>
    /// <returns>The strings read.</returns>
    /// <exception cref="InvalidDataException">An element is invalid.</exception>
    public ImmutableArray<string> ReadStringArray()
        => ReadArray(reader => reader.ReadString());

    private ByteReader ReadBlock()
    {
        int Length = ReadInt32();

        if (Length < 0 || Length > end - Position)
            throw new InvalidDataException("The length of a block is invalid.");

        ByteReader Result = new(data, Position, Position + Length);
        Position += Length;

        return Result;
    }

    private int Advance(int size)
    {
        if (size > end - Position)
            throw new InvalidDataException("The data is truncated.");

        int Result = Position;
        Position += size;

        return Result;
    }
}
