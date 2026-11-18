namespace CSharpV.Cawd.Interface;

/// <summary>
/// Reads and writes integers in little-endian order, whatever the order of the platform.
/// </summary>
internal static class LittleEndian
{
    /// <summary>
    /// Reads a 32-bit integer.
    /// </summary>
    /// <param name="buffer">The buffer to read.</param>
    /// <param name="offset">The position of the integer in the buffer.</param>
    /// <returns>The integer read.</returns>
    public static int ReadInt32(byte[] buffer, int offset)
        => (int)Read(buffer, offset, 4);

    /// <summary>
    /// Reads a 64-bit integer.
    /// </summary>
    /// <param name="buffer">The buffer to read.</param>
    /// <param name="offset">The position of the integer in the buffer.</param>
    /// <returns>The integer read.</returns>
    public static long ReadInt64(byte[] buffer, int offset)
        => Read(buffer, offset, 8);

    /// <summary>
    /// Writes a 32-bit integer.
    /// </summary>
    /// <param name="buffer">The buffer to write.</param>
    /// <param name="offset">The position of the integer in the buffer.</param>
    /// <param name="value">The integer to write.</param>
    public static void WriteInt32(byte[] buffer, int offset, int value)
        => Write(buffer, offset, 4, value);

    /// <summary>
    /// Writes a 64-bit integer.
    /// </summary>
    /// <param name="buffer">The buffer to write.</param>
    /// <param name="offset">The position of the integer in the buffer.</param>
    /// <param name="value">The integer to write.</param>
    public static void WriteInt64(byte[] buffer, int offset, long value)
        => Write(buffer, offset, 8, value);

    private static long Read(byte[] buffer, int offset, int size)
    {
        long Result = 0;

        for (int i = size - 1; i >= 0; i--)
            Result = (Result << 8) | buffer[offset + i];

        return Result;
    }

    private static void Write(byte[] buffer, int offset, int size, long value)
    {
        for (int i = 0; i < size; i++)
        {
            // Stryker disable once Bitwise : the result is cast to a byte, so >> and >>> give the same low 8 bits.
            buffer[offset + i] = (byte)(value >> (i * 8));
        }
    }
}
