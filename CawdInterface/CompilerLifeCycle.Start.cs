namespace CSharpV.Cawd.Interface;

using System;
using System.ComponentModel;
using System.IO;

/// <summary>
/// Starts the CAWD compiler and checks whether it is running.
/// </summary>
public static partial class CompilerLifeCycle
{
    /// <summary>
    /// Starts the CAWD compiler as a detached process, and returns immediately.
    /// </summary>
    /// <param name="compilerPath">The full path of the compiler executable.</param>
    /// <param name="pipeCount">The value of the <c>--pipe-count</c> compiler option, or 0 or a negative value to omit the option.</param>
    /// <param name="threadCount">The value of the <c>--thread-count</c> compiler option, or 0 or a negative value to omit the option.</param>
    /// <param name="timeout">The value of the <c>--timeout</c> compiler option, or 0 or a negative value to omit the option.</param>
    /// <exception cref="ArgumentNullException"><paramref name="compilerPath"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="compilerPath"/> is empty.</exception>
    public static void StartCompiler(string compilerPath, int pipeCount, int threadCount, int timeout)
    {
        Argument.ThrowIfNull(compilerPath);

        if (compilerPath.Length == 0)
            throw new ArgumentException("The compiler path is empty.", nameof(compilerPath));

        string Arguments = GetCompilerArguments(pipeCount, threadCount, timeout);
        string? WorkingDirectory = GetWorkingDirectory(compilerPath);

        try
        {
            StartOnCurrentPlatform(compilerPath, Arguments, WorkingDirectory);
        }
        catch (Win32Exception)
        {
            // The compiler cannot be started, and the client finds no pipe to open.
        }
    }

    private static string? GetWorkingDirectory(string compilerPath)
    {
        string? Folder = Path.GetDirectoryName(compilerPath);

        return string.IsNullOrEmpty(Folder) ? null : Folder;
    }
}
