namespace CSharpV.Cawd.Interface;

using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
#if NET
using System.Runtime.Versioning;
#endif

/// <summary>
/// Provides the Windows functions used to start a process that inherits no handle from the caller.
/// </summary>
#if NET
[SupportedOSPlatform("windows")]
#endif
internal static class NativeMethods
{
    private const uint CreateNoWindow = 0x08000000;

    /// <summary>
    /// Starts a process with no console window, that inherits no handle from the caller.
    /// </summary>
    /// <param name="applicationName">The full path of the executable.</param>
    /// <param name="commandLine">The command line, including the executable.</param>
    /// <param name="currentDirectory">The working directory of the process, or <see langword="null"/> to use that of the caller.</param>
    /// <exception cref="Win32Exception">The process could not be started.</exception>
    public static void StartProcess(string applicationName, string commandLine, string? currentDirectory)
    {
        // CreateProcess can modify the command line, so it is given a copy.
        char[] CommandLineBuffer = [.. commandLine, '\0'];
        StartupInfo StartupInfo = new() { Size = Marshal.SizeOf<StartupInfo>() };

        if (!CreateProcess(applicationName,
                           CommandLineBuffer,
                           IntPtr.Zero,
                           IntPtr.Zero,
                           inheritHandles: false,
                           CreateNoWindow,
                           IntPtr.Zero,
                           currentDirectory,
                           ref StartupInfo,
                           out ProcessInformation ProcessInformation))
        {
            throw new Win32Exception();
        }

        _ = CloseHandle(ProcessInformation.ThreadHandle);
        _ = CloseHandle(ProcessInformation.ProcessHandle);
    }

    [DllImport("kernel32.dll", EntryPoint = "CreateProcessW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateProcess(string applicationName,
                                             char[] commandLine,
                                             IntPtr processAttributes,
                                             IntPtr threadAttributes,
                                             [MarshalAs(UnmanagedType.Bool)] bool inheritHandles,
                                             uint creationFlags,
                                             IntPtr environment,
                                             string? currentDirectory,
                                             ref StartupInfo startupInfo,
                                             out ProcessInformation processInformation);

    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(IntPtr handle);
}
