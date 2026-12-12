namespace CSharpV.Cawd.Interface;

using System.Runtime.InteropServices;

/// <content>
/// Selects how to start the CAWD compiler on the current platform.
/// </content>
public static partial class CompilerLifeCycle
{
    private static void StartOnCurrentPlatform(string compilerPath, string arguments, string? workingDirectory)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            StartOnWindows(compilerPath, arguments, workingDirectory);
        else
            StartOnUnix(compilerPath, arguments, workingDirectory)?.Dispose();
    }
}
