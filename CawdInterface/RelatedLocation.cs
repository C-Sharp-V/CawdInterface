namespace CSharpV.Cawd.Interface;

using System;
using System.Diagnostics;

/// <summary>
/// Describes a location related to a diagnostic.
/// </summary>
[DebuggerDisplay("{Message,nq}")]
public sealed record RelatedLocation
{
    #region Init
    /// <summary>
    /// Gets the empty related location.
    /// </summary>
    public static RelatedLocation Empty { get; } = new();
    #endregion

    #region Properties
    /// <summary>
    /// Gets the message that explains the relation with the diagnostic. The default is an empty string.
    /// </summary>
    public string Message { get; init => field = value ?? throw new ArgumentNullException(nameof(value)); } = string.Empty;

    /// <summary>
    /// Gets the related location in the C# source. The default is <see cref="SourceSpan.Empty"/>.
    /// </summary>
    public SourceSpan Location { get; init => field = value ?? throw new ArgumentNullException(nameof(value)); } = SourceSpan.Empty;
    #endregion
}
