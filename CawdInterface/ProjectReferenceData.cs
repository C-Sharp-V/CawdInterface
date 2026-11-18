namespace CSharpV.Cawd.Interface;

using System.Collections.Immutable;

/// <summary>
/// Describes a reference to another project of the code base.
/// </summary>
public sealed record ProjectReferenceData
{
    #region Init
    /// <summary>
    /// Gets the empty reference.
    /// </summary>
    public static ProjectReferenceData Empty { get; } = new();
    #endregion

    #region Properties
    /// <summary>
    /// Gets the index of the referenced project in <see cref="CodeBase.Projects"/>. The default is 0.
    /// </summary>
    public int ProjectIndex { get; init; }

    /// <summary>
    /// Gets the aliases of the reference, or an empty array for the global alias only. The default is an empty array.
    /// </summary>
    public ImmutableArray<string> Aliases { get; init => field = value.IsDefault ? [] : value; } = [];
    #endregion

    #region Equality
    /// <inheritdoc/>
    public bool Equals(ProjectReferenceData? other)
        => other is not null &&
           ProjectIndex == other.ProjectIndex &&
           ValueEquality.AreEqual(Aliases, other.Aliases);

    /// <inheritdoc/>
    public override int GetHashCode()
        => ValueEquality.Combine(ProjectIndex, ValueEquality.GetHashCode(Aliases));
    #endregion
}
