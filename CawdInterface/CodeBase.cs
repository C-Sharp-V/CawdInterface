namespace CSharpV.Cawd.Interface;

using System;
using System.Collections.Immutable;
using System.Diagnostics;

/// <summary>
/// Describes a C# code base to verify.
/// </summary>
[DebuggerDisplay("{TriggerFilePath,nq}")]
public sealed record CodeBase
{
    #region Init
    /// <summary>
    /// Gets the empty code base. It contains no project, and is therefore not valid.
    /// </summary>
    public static CodeBase Empty { get; } = new();
    #endregion

    #region Properties
    /// <summary>
    /// Gets the path of a file filled with the summary of a verification, or an empty string if the client doesn't use a trigger file. The default is an empty string.
    /// </summary>
    public string TriggerFilePath { get; init => field = value ?? throw new ArgumentNullException(nameof(value)); } = string.Empty;

    /// <summary>
    /// Gets the projects of the code base. The default is an empty array.
    /// </summary>
    public ImmutableArray<ProjectData> Projects { get; init => field = value.IsDefault ? [] : value; } = [];

    /// <summary>
    /// Gets the documentation comment IDs of the types to verify, or an empty array to verify all the types declared in the source of the projects. The default is an empty array.
    /// </summary>
    public ImmutableArray<string> SymbolIds { get; init => field = value.IsDefault ? [] : value; } = [];
    #endregion

    #region Equality
    /// <inheritdoc/>
    public bool Equals(CodeBase? other)
        => other is not null &&
           TriggerFilePath == other.TriggerFilePath &&
           ValueEquality.AreEqual(Projects, other.Projects) &&
           ValueEquality.AreEqual(SymbolIds, other.SymbolIds);

    /// <inheritdoc/>
    public override int GetHashCode()
        => ValueEquality.Combine(ValueEquality.GetHashCode(TriggerFilePath),
                                 ValueEquality.GetHashCode(Projects),
                                 ValueEquality.GetHashCode(SymbolIds));
    #endregion
}
