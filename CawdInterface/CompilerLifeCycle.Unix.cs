namespace CSharpV.Cawd.Interface;

using System.ComponentModel;
using System.Diagnostics;
using System.Text;

/// <summary>
/// Starts the CAWD compiler and checks whether it is running.
/// </summary>
public static partial class CompilerLifeCycle
{
    private const string UnixShell = "/bin/sh";

    // The compiler is started in the background by the shell, which exits immediately. $0 is the compiler path, and $@ its arguments.
    private const string UnixScript = "if command -v setsid >/dev/null 2>&1; then setsid \"$0\" \"$@\" </dev/null >/dev/null 2>&1 & else set -m; \"$0\" \"$@\" </dev/null >/dev/null 2>&1 & fi";

    /// <summary>
    /// Starts the CAWD compiler through the shell, as on Linux and macOS.
    /// </summary>
    /// <param name="compilerPath">The full path of the compiler executable.</param>
    /// <param name="arguments">The options passed to the compiler, as returned by <see cref="GetCompilerArguments"/>.</param>
    /// <param name="workingDirectory">The working directory of the compiler, or <see langword="null"/> to use that of the caller.</param>
    /// <returns>The shell process, which the caller disposes.</returns>
    /// <exception cref="Win32Exception">The shell could not be started.</exception>
    internal static Process? StartOnUnix(string compilerPath, string arguments, string? workingDirectory)
        => Process.Start(CreateUnixStartInfo(compilerPath, arguments, workingDirectory));

    /// <summary>
    /// Creates the information used to start the compiler through the shell on Linux and macOS.
    /// </summary>
    /// <param name="compilerPath">The full path of the compiler executable.</param>
    /// <param name="arguments">The options passed to the compiler, as returned by <see cref="GetCompilerArguments"/>.</param>
    /// <param name="workingDirectory">The working directory of the compiler, or <see langword="null"/> to use that of the caller.</param>
    /// <returns>The information to start the shell.</returns>
    internal static ProcessStartInfo CreateUnixStartInfo(string compilerPath, string arguments, string? workingDirectory)
        => new(UnixShell, $"-c {QuoteArgument(UnixScript)} {QuoteArgument(compilerPath)}{arguments}")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = workingDirectory ?? string.Empty,
        };

    /// <summary>
    /// Quotes an argument, so that a process started with <see cref="ProcessStartInfo.Arguments"/> receives it unchanged.
    /// </summary>
    /// <param name="argument">The argument.</param>
    /// <returns>The quoted argument.</returns>
    internal static string QuoteArgument(string argument)
    {
        StringBuilder Builder = new("\"");
        int BackslashCount = 0;

        foreach (char Character in argument)
        {
            if (Character == '\\')
            {
                BackslashCount++;
                continue;
            }

            // Backslashes are escaped only when they precede a quote.
            int EscapedCount = Character == '"' ? (BackslashCount * 2) + 1 : BackslashCount;
            _ = Builder.Append('\\', EscapedCount).Append(Character);
            BackslashCount = 0;
        }

        return Builder.Append('\\', BackslashCount * 2).Append('"').ToString();
    }
}
