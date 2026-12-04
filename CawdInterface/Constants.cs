namespace CSharpV.Cawd.Interface;

/// <summary>
/// Provides the constants shared by the components of the CAWD toolchain.
/// </summary>
public static class Constants
{
    /// <summary>
    /// The size of the input and output buffers of the pipes that are used to exchange a C# code base and the result of its verification.
    /// In version 1.0 of the data exchange it was also the maximum size of a frame, and a client of version 1.0 still cannot read a larger frame.
    /// </summary>
    public const int PipeSize = 100000;

    /// <summary>
    /// The maximum number of pipes the interface allows.
    /// </summary>
    public const int MaxPipeCount = 16384;

    /// <summary>
    /// The default number of pipes the compiler should support.
    /// </summary>
    public const int DefaultPipeCount = 16;

    /// <summary>
    /// The interval between two <see cref="Notification.Busy"/> notifications, in seconds.
    /// </summary>
    public const double BusyInterval = 1.0;

    /// <summary>
    /// The size of the length that precedes the content of a frame.
    /// </summary>
    public const int FrameHeaderSize = 4;

    /// <summary>
    /// The size of the header of a request, which contains the length, the version and the compilation ID.
    /// </summary>
    public const int RequestHeaderSize = 20;

    /// <summary>
    /// The maximum size of a frame, length included: the largest length of a byte array in .NET.
    /// </summary>
    public const int MaxFrameSize = 2147483591;

    /// <summary>
    /// The time a reader waits for the next bytes of a frame before it decides that the writer was interrupted, in seconds.
    /// </summary>
    public const double TransferTimeout = 10.0;
}
