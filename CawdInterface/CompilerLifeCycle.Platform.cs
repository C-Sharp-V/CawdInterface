namespace CSharpV.Cawd.Interface;

using System.Runtime.InteropServices;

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
