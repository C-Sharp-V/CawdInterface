namespace CSharpV.Cawd.Interface;

using System;
using System.IO;

/// <summary>
/// Provides methods to exchange data using pipes.
/// </summary>
public static partial class DataExchange
{
    private const int RequestHeaderSize = 16;
    private const int MajorVersionOffset = Constants.FrameHeaderSize;
    private const int MinorVersionOffset = MajorVersionOffset + 4;
    private const int CompilationIdOffset = MinorVersionOffset + 4;
    private const int RequestDataOffset = CompilationIdOffset + 8;

    /// <summary>
    /// Decodes the length at the beginning of a frame.
    /// </summary>
    /// <param name="header">The first bytes of the frame, at least <see cref="Constants.FrameHeaderSize"/> of them.</param>
    /// <param name="isRequest"><see langword="true"/> for the frame of a request, <see langword="false"/> for that of a result.</param>
    /// <param name="length">The length of the content when the method returns <see langword="true"/>; otherwise, 0.</param>
    /// <returns><see langword="true"/> if the length is valid; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="header"/> is <see langword="null"/>.</exception>
    public static bool TryGetFrameLength(byte[] header, bool isRequest, out int length)
    {
        Argument.ThrowIfNull(header);

        length = 0;

        if (header.Length < Constants.FrameHeaderSize)
            return false;

        int Length = LittleEndian.ReadInt32(header, 0);
        int MinLength = isRequest ? RequestHeaderSize : 0;

        if (Length < MinLength || Length > Constants.PipeSize - Constants.FrameHeaderSize)
            return false;

        length = Length;
        return true;
    }

    /// <summary>
    /// Creates the frame of a request.
    /// </summary>
    /// <param name="bufferBlock">The request.</param>
    /// <returns>A new buffer that contains the frame, length included.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="bufferBlock"/> is <see langword="null"/>.</exception>
    public static byte[] GetBufferBlockBytes(BufferBlock bufferBlock)
    {
        Argument.ThrowIfNull(bufferBlock);

        byte[] Result = new byte[RequestDataOffset + bufferBlock.Data.Length];
        LittleEndian.WriteInt32(Result, 0, RequestHeaderSize + bufferBlock.Data.Length);
        LittleEndian.WriteInt32(Result, MajorVersionOffset, bufferBlock.MajorVersion);
        LittleEndian.WriteInt32(Result, MinorVersionOffset, bufferBlock.MinorVersion);
        LittleEndian.WriteInt64(Result, CompilationIdOffset, bufferBlock.CompilationId);
        Array.Copy(bufferBlock.Data, 0, Result, RequestDataOffset, bufferBlock.Data.Length);

        return Result;
    }

    /// <summary>
    /// Reads a request from its frame.
    /// </summary>
    /// <param name="buffer">The complete frame of the request, length included.</param>
    /// <returns>The request, or a request with default values if the frame is invalid.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="buffer"/> is <see langword="null"/>.</exception>
    public static BufferBlock ToBufferBlock(byte[] buffer)
    {
        Argument.ThrowIfNull(buffer);

        if (!IsValidFrame(buffer, isRequest: true))
            return new BufferBlock();

        byte[] Data = new byte[buffer.Length - RequestDataOffset];
        Array.Copy(buffer, RequestDataOffset, Data, 0, Data.Length);

        return new BufferBlock()
        {
            MajorVersion = LittleEndian.ReadInt32(buffer, MajorVersionOffset),
            MinorVersion = LittleEndian.ReadInt32(buffer, MinorVersionOffset),
            CompilationId = LittleEndian.ReadInt64(buffer, CompilationIdOffset),
            Data = Data,
        };
    }

    /// <summary>
    /// Creates the frame of a verification result.
    /// </summary>
    /// <param name="verificationResult">The verification result.</param>
    /// <param name="truncate"><see langword="true"/> to remove some of the data if the frame doesn't fit within <see cref="Constants.PipeSize"/>; otherwise, <see langword="false"/>.</param>
    /// <returns>A new buffer that contains the frame, length included.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="verificationResult"/> is <see langword="null"/>.</exception>
    public static byte[] GetVerificationResultBytes(VerificationResult verificationResult, bool truncate)
    {
        Argument.ThrowIfNull(verificationResult);

        byte[] Content = Serializer.SerializeVerificationResult(verificationResult);

        if (truncate && !Fits(Content))
            Content = Serializer.SerializeVerificationResult(TruncateToFit(verificationResult));

        byte[] Result = new byte[Constants.FrameHeaderSize + Content.Length];
        LittleEndian.WriteInt32(Result, 0, Content.Length);
        Array.Copy(Content, 0, Result, Constants.FrameHeaderSize, Content.Length);

        return Result;
    }

    /// <summary>
    /// Reads a verification result from its frame.
    /// </summary>
    /// <param name="buffer">The complete frame of the verification result, length included.</param>
    /// <returns>The verification result, or a result with a compilation ID of 0 and the <see cref="VerificationStatus.Failed"/> status if the frame is invalid.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="buffer"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidDataException">The frame is valid but its content cannot be deserialized.</exception>
    public static VerificationResult ToVerificationResult(byte[] buffer)
    {
        Argument.ThrowIfNull(buffer);

        if (!IsValidFrame(buffer, isRequest: false))
            return VerificationResult.Empty;

        byte[] Content = new byte[buffer.Length - Constants.FrameHeaderSize];
        Array.Copy(buffer, Constants.FrameHeaderSize, Content, 0, Content.Length);

        return Serializer.DeserializeVerificationResult(Content);
    }

    private static bool IsValidFrame(byte[] buffer, bool isRequest)
        => TryGetFrameLength(buffer, isRequest, out int Length) && buffer.Length == Constants.FrameHeaderSize + Length;

    private static bool Fits(byte[] content)
        => Constants.FrameHeaderSize + content.Length <= Constants.PipeSize;
}
