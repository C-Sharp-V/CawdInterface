namespace CSharpV.Cawd.Interface;

using System.Globalization;
using System.Text;

/// <summary>
/// Starts the CAWD compiler and checks whether it is running.
/// </summary>
public static partial class CompilerLifeCycle
{
    /// <summary>
    /// Gets the options passed to the compiler.
    /// </summary>
    /// <param name="pipeCount">The value of the <c>--pipe-count</c> option.</param>
    /// <param name="threadCount">The value of the <c>--thread-count</c> option.</param>
    /// <param name="timeout">The value of the <c>--timeout</c> option.</param>
    /// <returns>The options with a positive value, each preceded by a space.</returns>
    internal static string GetCompilerArguments(int pipeCount, int threadCount, int timeout)
    {
        StringBuilder Builder = new();
        AppendOption(Builder, "--pipe-count", pipeCount);
        AppendOption(Builder, "--thread-count", threadCount);
        AppendOption(Builder, "--timeout", timeout);

        return Builder.ToString();
    }

    private static void AppendOption(StringBuilder builder, string name, int value)
    {
        if (value > 0)
            _ = builder.Append(' ').Append(name).Append(' ').Append(value.ToString(CultureInfo.InvariantCulture));
    }
}
