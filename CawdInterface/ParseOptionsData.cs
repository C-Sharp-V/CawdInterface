namespace CSharpV.Cawd.Interface;

using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

/// <summary>
/// Holds the parse options of a compilation.
/// </summary>
public sealed record ParseOptionsData
{
    #region Init
    /// <summary>
    /// Gets the empty parse options.
    /// </summary>
    public static ParseOptionsData Empty { get; } = new();
    #endregion

    #region Properties
    /// <summary>
    /// Gets the C# language version. The default is <see cref="LanguageVersion.Default"/>.
    /// </summary>
    public LanguageVersion LanguageVersion { get; init; }

    /// <summary>
    /// Gets the defined preprocessor symbols. The default is an empty array.
    /// </summary>
    public ImmutableArray<string> PreprocessorSymbols { get; init => field = value.IsDefault ? [] : value; } = [];

    /// <summary>
    /// Gets the documentation mode. The default is <see cref="DocumentationMode.None"/>.
    /// </summary>
    public DocumentationMode DocumentationMode { get; init; }

    /// <summary>
    /// Gets the parser features. The default is an empty dictionary.
    /// </summary>
    public ImmutableDictionary<string, string> Features { get; init => field = value ?? throw new ArgumentNullException(nameof(value)); } = ImmutableDictionary.Create<string, string>();
    #endregion

    #region Equality
    /// <inheritdoc/>
    public bool Equals(ParseOptionsData? other)
        => other is not null &&
           LanguageVersion == other.LanguageVersion &&
           ValueEquality.AreEqual(PreprocessorSymbols, other.PreprocessorSymbols) &&
           DocumentationMode == other.DocumentationMode &&
           ValueEquality.AreEqual(Features, other.Features);

    /// <inheritdoc/>
    public override int GetHashCode()
        => ValueEquality.Combine(LanguageVersion.GetHashCode(),
                                 ValueEquality.GetHashCode(PreprocessorSymbols),
                                 DocumentationMode.GetHashCode(),
                                 ValueEquality.GetHashCode(Features));
    #endregion
}
