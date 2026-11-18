namespace CSharpV.Cawd.Interface;

using System;
using System.Diagnostics;

/// <summary>
/// Describes a type or a member excluded from the verification.
/// </summary>
[DebuggerDisplay("{Name,nq}")]
public sealed record UnverifiedSymbolData
{
    #region Init
    /// <summary>
    /// Gets the empty symbol.
    /// </summary>
    public static UnverifiedSymbolData Empty { get; } = new();
    #endregion

    #region Properties
    /// <summary>
    /// Gets the name of the type or the member. The default is an empty string.
    /// </summary>
    public string Name { get; init => field = value ?? throw new ArgumentNullException(nameof(value)); } = string.Empty;

    /// <summary>
    /// Gets the reason for the exclusion, as written in the <c>&lt;unverified&gt;</c> tag. The default is an empty string.
    /// </summary>
    public string Description { get; init => field = value ?? throw new ArgumentNullException(nameof(value)); } = string.Empty;

    /// <summary>
    /// Gets the location of the name of the type or the member. The default is <see cref="SourceSpan.Empty"/>.
    /// </summary>
    public SourceSpan Location { get; init => field = value ?? throw new ArgumentNullException(nameof(value)); } = SourceSpan.Empty;
    #endregion
}
