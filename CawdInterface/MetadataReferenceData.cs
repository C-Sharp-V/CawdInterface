namespace CSharpV.Cawd.Interface;

using System;
using System.Collections.Immutable;
using System.Diagnostics;

/// <summary>
/// Describes an assembly referenced by a compilation.
/// </summary>
[DebuggerDisplay("{FilePath,nq}")]
public sealed record MetadataReferenceData
{
    #region Init
    /// <summary>
    /// Gets the empty reference.
    /// </summary>
    public static MetadataReferenceData Empty { get; } = new();
    #endregion

    #region Properties
    /// <summary>
    /// Gets the path of the assembly file. The default is an empty string.
    /// </summary>
    public string FilePath { get; init => field = value ?? throw new ArgumentNullException(nameof(value)); } = string.Empty;

    /// <summary>
    /// Gets the aliases of the reference, or an empty array for the global alias only. The default is an empty array.
    /// </summary>
    public ImmutableArray<string> Aliases { get; init => field = value.IsDefault ? [] : value; } = [];

    /// <summary>
    /// Gets a value indicating whether the interop types of the assembly are embedded in the compilation. The default is <see langword="false"/>.
    /// </summary>
    public bool EmbedInteropTypes { get; init; }
    #endregion

    #region Equality
    /// <inheritdoc/>
    public bool Equals(MetadataReferenceData? other)
        => other is not null &&
           FilePath == other.FilePath &&
           ValueEquality.AreEqual(Aliases, other.Aliases) &&
           EmbedInteropTypes == other.EmbedInteropTypes;

    /// <inheritdoc/>
    public override int GetHashCode()
        => ValueEquality.Combine(ValueEquality.GetHashCode(FilePath),
                                 ValueEquality.GetHashCode(Aliases),
                                 EmbedInteropTypes.GetHashCode());
    #endregion
}
