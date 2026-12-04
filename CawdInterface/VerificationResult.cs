namespace CSharpV.Cawd.Interface;

using System;
using System.Collections.Immutable;
using System.Diagnostics;

/// <summary>
/// Describes the result of the verification of a code base.
/// </summary>
[DebuggerDisplay("{CompilationId}: {Status}")]
public sealed record VerificationResult
{
    #region Init
    /// <summary>
    /// Gets the empty result, with a compilation ID of 0 and the <see cref="VerificationStatus.Failed"/> status.
    /// </summary>
    public static VerificationResult Empty { get; } = new();
    #endregion

    #region Properties
    /// <summary>
    /// Gets the compilation ID of the code base to which this result applies. The default is 0.
    /// </summary>
    public long CompilationId { get; init; }

    /// <summary>
    /// Gets the outcome of the verification. The default is <see cref="VerificationStatus.Failed"/>.
    /// </summary>
    public VerificationStatus Status { get; init; }

    /// <summary>
    /// Gets the reason of the status when it is <see cref="VerificationStatus.InvalidCodeBase"/> or <see cref="VerificationStatus.Failed"/>. The default is an empty string.
    /// </summary>
    public string Message { get; init => field = value ?? throw new ArgumentNullException(nameof(value)); } = string.Empty;

    /// <summary>
    /// Gets the diagnostics to report to the user. The default is an empty array.
    /// </summary>
    public ImmutableArray<VerificationDiagnostic> Diagnostics { get; init => field = value.IsDefault ? [] : value; } = [];

    /// <summary>
    /// Gets the types and members excluded from the verification. The default is an empty array.
    /// </summary>
    public ImmutableArray<UnverifiedSymbolData> UnverifiedSymbols { get; init => field = value.IsDefault ? [] : value; } = [];

    /// <summary>
    /// Gets the assemblies whose declarations are trusted without verification. The default is an empty array.
    /// </summary>
    public ImmutableArray<TrustedAssemblyData> TrustedAssemblies { get; init => field = value.IsDefault ? [] : value; } = [];

    /// <summary>
    /// Gets a value indicating whether some of the data was removed to fit the result within <see cref="Constants.PipeSize"/>, which happens only for a client of version 1.0. The default is <see langword="false"/>.
    /// </summary>
    public bool IsTruncated { get; init; }
    #endregion

    #region Equality
    /// <inheritdoc/>
    public bool Equals(VerificationResult? other)
        => other is not null &&
           CompilationId == other.CompilationId &&
           Status == other.Status &&
           Message == other.Message &&
           ValueEquality.AreEqual(Diagnostics, other.Diagnostics) &&
           ValueEquality.AreEqual(UnverifiedSymbols, other.UnverifiedSymbols) &&
           ValueEquality.AreEqual(TrustedAssemblies, other.TrustedAssemblies) &&
           IsTruncated == other.IsTruncated;

    /// <inheritdoc/>
    public override int GetHashCode()
        => ValueEquality.Combine(CompilationId.GetHashCode(),
                                 Status.GetHashCode(),
                                 ValueEquality.GetHashCode(Message),
                                 ValueEquality.GetHashCode(Diagnostics),
                                 ValueEquality.GetHashCode(UnverifiedSymbols),
                                 ValueEquality.GetHashCode(TrustedAssemblies),
                                 IsTruncated.GetHashCode());
    #endregion
}
