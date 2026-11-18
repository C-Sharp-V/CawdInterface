namespace CSharpV.Cawd.Interface;

using System;
using System.Globalization;

/// <summary>
/// Provides the names of the pipes used to connect to the CAWD compiler.
/// </summary>
public static class PipeFormat
{
    private const string PipeGuid = "4A52C743-E7B5-40BF-A787-945792B65156";

    /// <summary>
    /// Gets the name of a pipe.
    /// </summary>
    /// <param name="pipeIndex">The index of the pipe.</param>
    /// <returns>The pipe name.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="pipeIndex"/> is negative, or greater than or equal to <see cref="Constants.MaxPipeCount"/>.</exception>
    public static string GetPipeName(int pipeIndex)
    {
        Argument.ThrowIfOutOfRange(pipeIndex, Constants.MaxPipeCount);

        return $"{Hashing.GetUserHashName(PipeGuid)}-#{pipeIndex.ToString(CultureInfo.InvariantCulture)}";
    }
}
