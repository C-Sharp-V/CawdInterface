namespace CSharpV.Cawd.Interface;

/// <summary>
/// Provides the constants shared by the components of the CAWD toolchain.
/// </summary>
public static class Constants
{
    /// <summary>
    /// The size of the pipes that are used to exchange a C# code base and the result of its verification.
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
}
