namespace CSharpV.Cawd.Interface;

using System;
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
    public IntPtr ProcessHandle;

    /// <summary>
    /// The handle of the primary thread of the new process.
    /// </summary>
    public IntPtr ThreadHandle;

    /// <summary>
    /// The identifier of the new process.
    /// </summary>
    public int ProcessId;

    /// <summary>
    /// The identifier of the primary thread of the new process.
    /// </summary>
    public int ThreadId;
}
