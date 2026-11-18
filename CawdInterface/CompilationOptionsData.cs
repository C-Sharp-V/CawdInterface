namespace CSharpV.Cawd.Interface;

using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

/// <summary>
/// Holds the options of a compilation.
/// </summary>
public sealed record CompilationOptionsData
{
    #region Init
    /// <summary>
    /// Gets the empty compilation options.
    /// </summary>
    public static CompilationOptionsData Empty { get; } = new();
    #endregion

    #region Properties
    /// <summary>
    /// Gets the kind of output. The default is <see cref="OutputKind.ConsoleApplication"/>.
    /// </summary>
    public OutputKind OutputKind { get; init; }

    /// <summary>
    /// Gets the default nullable context. The default is <see cref="NullableContextOptions.Disable"/>.
    /// </summary>
    public NullableContextOptions NullableContextOptions { get; init; }

    /// <summary>
    /// Gets a value indicating whether unsafe code is allowed. The default is <see langword="false"/>.
    /// </summary>
    public bool AllowUnsafe { get; init; }

    /// <summary>
    /// Gets a value indicating whether the default context of integer arithmetic is checked. The default is <see langword="false"/>.
    /// </summary>
    public bool CheckOverflow { get; init; }

    /// <summary>
    /// Gets the target platform. The default is <see cref="Platform.AnyCpu"/>.
    /// </summary>
    public Platform Platform { get; init; }

    /// <summary>
    /// Gets the report option for all warnings. The default is <see cref="ReportDiagnostic.Default"/>.
    /// </summary>
    public ReportDiagnostic GeneralDiagnosticOption { get; init; }

    /// <summary>
    /// Gets the report option of specific diagnostics, by diagnostic ID. The default is an empty dictionary.
    /// </summary>
    public ImmutableDictionary<string, ReportDiagnostic> SpecificDiagnosticOptions { get; init => field = value ?? throw new ArgumentNullException(nameof(value)); } = ImmutableDictionary.Create<string, ReportDiagnostic>();
    #endregion

    #region Equality
    /// <inheritdoc/>
    public bool Equals(CompilationOptionsData? other)
        => other is not null &&
           OutputKind == other.OutputKind &&
           NullableContextOptions == other.NullableContextOptions &&
           AllowUnsafe == other.AllowUnsafe &&
           CheckOverflow == other.CheckOverflow &&
           Platform == other.Platform &&
           GeneralDiagnosticOption == other.GeneralDiagnosticOption &&
           ValueEquality.AreEqual(SpecificDiagnosticOptions, other.SpecificDiagnosticOptions);

    /// <inheritdoc/>
    public override int GetHashCode()
        => ValueEquality.Combine(OutputKind.GetHashCode(),
                                 NullableContextOptions.GetHashCode(),
                                 AllowUnsafe.GetHashCode(),
                                 CheckOverflow.GetHashCode(),
                                 Platform.GetHashCode(),
                                 GeneralDiagnosticOption.GetHashCode(),
                                 ValueEquality.GetHashCode(SpecificDiagnosticOptions));
    #endregion
}
