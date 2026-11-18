namespace CSharpV.Cawd.Interface;

using System;
using System.Diagnostics;
using Microsoft.CodeAnalysis.Text;

/// <summary>
/// Describes a location in the C# source of a code base.
/// </summary>
[DebuggerDisplay("{FilePath,nq}")]
public sealed record SourceSpan
{
    #region Init
    /// <summary>
    /// Gets the empty location, with no counterpart in the C# source.
    /// </summary>
    public static SourceSpan Empty { get; } = new();
    #endregion

    #region Properties
    /// <summary>
    /// Gets the path of the syntax tree, as given in <see cref="SourceFile.FilePath"/>, or an empty string if the location has no counterpart in the C# source. The default is an empty string.
    /// </summary>
    public string FilePath { get; init => field = value ?? throw new ArgumentNullException(nameof(value)); } = string.Empty;

    /// <summary>
    /// Gets the span in the syntax tree. The default is an empty span at the beginning of the tree.
    /// </summary>
    public TextSpan Span { get; init; }

    /// <summary>
    /// Gets the lines and columns of <see cref="Span"/>. The default is an empty span at the beginning of the tree.
    /// </summary>
    public LinePositionSpan LineSpan { get; init; }
    #endregion
}
