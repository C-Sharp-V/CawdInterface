namespace CSharpV.Cawd.Interface;

using System.Runtime.InteropServices;

/// <summary>
/// The PROCESS_INFORMATION structure of the Windows API.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
internal struct ProcessInformation
{
    /// <summary>
    /// The handle of the new process.
    /// </summary>
    public nint ProcessHandle;

    /// <summary>
    /// The handle of the primary thread of the new process.
    /// </summary>
    public nint ThreadHandle;

    /// <summary>
    /// The identifier of the new process.
    /// </summary>
    public int ProcessId;

    /// <summary>
    /// The identifier of the primary thread of the new process.
    /// </summary>
    public int ThreadId;
}
