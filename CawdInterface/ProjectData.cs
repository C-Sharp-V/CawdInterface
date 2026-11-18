namespace CSharpV.Cawd.Interface;

using System;
using System.Collections.Immutable;
using System.Diagnostics;

/// <summary>
/// Describes one compilation of a code base.
/// </summary>
[DebuggerDisplay("{AssemblyName,nq}")]
public sealed record ProjectData
{
    #region Init
    /// <summary>
    /// Gets the empty project.
    /// </summary>
    public static ProjectData Empty { get; } = new();
    #endregion

    #region Properties
    /// <summary>
    /// Gets the path of the project file. The default is an empty string.
    /// </summary>
    public string ProjectFilePath { get; init => field = value ?? throw new ArgumentNullException(nameof(value)); } = string.Empty;

    /// <summary>
    /// Gets the name of the assembly of the compilation. The default is an empty string.
    /// </summary>
    public string AssemblyName { get; init => field = value ?? throw new ArgumentNullException(nameof(value)); } = string.Empty;

    /// <summary>
    /// Gets the source of the compilation, one element per syntax tree, in the order of the compilation. The default is an empty array.
    /// </summary>
    public ImmutableArray<SourceFile> SourceFiles { get; init => field = value.IsDefault ? [] : value; } = [];

    /// <summary>
    /// Gets the assemblies referenced by the compilation. The default is an empty array.
    /// </summary>
    public ImmutableArray<MetadataReferenceData> MetadataReferences { get; init => field = value.IsDefault ? [] : value; } = [];

    /// <summary>
    /// Gets the other projects of the code base referenced by this project as compilations. The default is an empty array.
    /// </summary>
    public ImmutableArray<ProjectReferenceData> ProjectReferences { get; init => field = value.IsDefault ? [] : value; } = [];

    /// <summary>
    /// Gets the options used to parse the source. The default is <see cref="ParseOptionsData.Empty"/>.
    /// </summary>
    public ParseOptionsData ParseOptions { get; init => field = value ?? throw new ArgumentNullException(nameof(value)); } = ParseOptionsData.Empty;

    /// <summary>
    /// Gets the options of the compilation. The default is <see cref="CompilationOptionsData.Empty"/>.
    /// </summary>
    public CompilationOptionsData CompilationOptions { get; init => field = value ?? throw new ArgumentNullException(nameof(value)); } = CompilationOptionsData.Empty;
    #endregion

    #region Equality
    /// <inheritdoc/>
    public bool Equals(ProjectData? other)
        => other is not null &&
           ProjectFilePath == other.ProjectFilePath &&
           AssemblyName == other.AssemblyName &&
           ValueEquality.AreEqual(SourceFiles, other.SourceFiles) &&
           ValueEquality.AreEqual(MetadataReferences, other.MetadataReferences) &&
           ValueEquality.AreEqual(ProjectReferences, other.ProjectReferences) &&
           ParseOptions.Equals(other.ParseOptions) &&
           CompilationOptions.Equals(other.CompilationOptions);

    /// <inheritdoc/>
    public override int GetHashCode()
        => ValueEquality.Combine(ValueEquality.GetHashCode(ProjectFilePath),
                                 ValueEquality.GetHashCode(AssemblyName),
                                 ValueEquality.GetHashCode(SourceFiles),
                                 ValueEquality.GetHashCode(MetadataReferences),
                                 ValueEquality.GetHashCode(ProjectReferences),
                                 ParseOptions.GetHashCode(),
                                 CompilationOptions.GetHashCode());
    #endregion
}
