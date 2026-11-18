namespace CSharpV.Cawd.Interface;

using System;
using System.Collections.Immutable;
using System.Diagnostics;
using Microsoft.CodeAnalysis;

/// <summary>
/// Describes one diagnostic of a verification.
/// </summary>
[DebuggerDisplay("{Id,nq}: {Message,nq}")]
public sealed record VerificationDiagnostic
{
    #region Init
    /// <summary>
    /// Gets the empty diagnostic.
    /// </summary>
    public static VerificationDiagnostic Empty { get; } = new();
    #endregion

    #region Properties
    /// <summary>
    /// Gets the identifier of the diagnostic. The default is an empty string.
    /// </summary>
    public string Id { get; init => field = value ?? throw new ArgumentNullException(nameof(value)); } = string.Empty;

    /// <summary>
    /// Gets the severity of the diagnostic. The default is <see cref="DiagnosticSeverity.Hidden"/>.
    /// </summary>
    public DiagnosticSeverity Severity { get; init; }

    /// <summary>
    /// Gets the message of the diagnostic. The default is an empty string.
    /// </summary>
    public string Message { get; init => field = value ?? throw new ArgumentNullException(nameof(value)); } = string.Empty;

    /// <summary>
    /// Gets the location of the diagnostic in the C# source. The default is <see cref="SourceSpan.Empty"/>.
    /// </summary>
    public SourceSpan Location { get; init => field = value ?? throw new ArgumentNullException(nameof(value)); } = SourceSpan.Empty;

    /// <summary>
    /// Gets other locations related to the diagnostic. The default is an empty array.
    /// </summary>
    public ImmutableArray<RelatedLocation> RelatedLocations { get; init => field = value.IsDefault ? [] : value; } = [];
    #endregion

    #region Equality
    /// <inheritdoc/>
    public bool Equals(VerificationDiagnostic? other)
        => other is not null &&
           Id == other.Id &&
           Severity == other.Severity &&
           Message == other.Message &&
           Location.Equals(other.Location) &&
           ValueEquality.AreEqual(RelatedLocations, other.RelatedLocations);

    /// <inheritdoc/>
    public override int GetHashCode()
        => ValueEquality.Combine(ValueEquality.GetHashCode(Id),
                                 Severity.GetHashCode(),
                                 ValueEquality.GetHashCode(Message),
                                 Location.GetHashCode(),
                                 ValueEquality.GetHashCode(RelatedLocations));
    #endregion
}
