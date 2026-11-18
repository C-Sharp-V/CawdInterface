namespace CSharpV.Cawd.Interface;

using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

/// <summary>
/// Validates arguments the same way in .NET 10 and .NET Standard 2.0.
/// </summary>
internal static class Argument
{
    /// <summary>
    /// Throws an exception if <paramref name="argument"/> is <see langword="null"/>.
    /// </summary>
    /// <param name="argument">The argument to check.</param>
    /// <param name="paramName">The name of the parameter.</param>
    /// <exception cref="ArgumentNullException"><paramref name="argument"/> is <see langword="null"/>.</exception>
#if NET
    public static void ThrowIfNull([NotNull] object? argument, [CallerArgumentExpression(nameof(argument))] string? paramName = null)
        => ArgumentNullException.ThrowIfNull(argument, paramName);
#else
    public static void ThrowIfNull([NotNull] object? argument, [CallerArgumentExpression(nameof(argument))] string? paramName = null)
    {
        if (argument is null)
            throw new ArgumentNullException(paramName);
    }
#endif

    /// <summary>
    /// Throws an exception if <paramref name="value"/> is negative, or greater than or equal to <paramref name="limit"/>.
    /// </summary>
    /// <param name="value">The value to check.</param>
    /// <param name="limit">The exclusive upper bound of the value.</param>
    /// <param name="paramName">The name of the parameter.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is negative, or greater than or equal to <paramref name="limit"/>.</exception>
    public static void ThrowIfOutOfRange(int value, int limit, [CallerArgumentExpression(nameof(value))] string? paramName = null)
    {
#if NET
        ArgumentOutOfRangeException.ThrowIfNegative(value, paramName);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(value, limit, paramName);
#else
        if (value < 0 || value >= limit)
            throw new ArgumentOutOfRangeException(paramName, value, $"The value must be non-negative and less than {limit}.");
#endif
    }
}
