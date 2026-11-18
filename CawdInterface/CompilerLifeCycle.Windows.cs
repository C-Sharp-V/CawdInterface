namespace CSharpV.Cawd.Interface;

using System;
using System.IO;
#if NET
using System.Runtime.Versioning;
#endif

/// <summary>
/// Starts the CAWD compiler and checks whether it is running.
/// </summary>
public static partial class CompilerLifeCycle
{
#if NET
    [SupportedOSPlatform("windows")]
#endif
    private static void StartOnWindows(string compilerPath, string arguments, string? workingDirectory)
    {
        // The command interpreter starts the compiler and exits immediately, so that the compiler is not a descendant of the caller.
        // With /b, the compiler shares the console of the interpreter, which has no window and is not the console of the caller.
        string CommandInterpreter = Path.Combine(Environment.SystemDirectory, "cmd.exe");
        string CommandLine = $"\"{CommandInterpreter}\" /d /c start \"\" /b \"{compilerPath}\"{arguments}";

        NativeMethods.StartProcess(CommandInterpreter, CommandLine, workingDirectory);
    }
}
