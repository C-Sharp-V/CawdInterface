namespace CSharpV.Cawd.Interface;

using System;
using System.Diagnostics;

/// <summary>
/// Describes an assembly whose declarations are trusted without verification.
/// </summary>
[DebuggerDisplay("{Name,nq} {Version}")]
public sealed record TrustedAssemblyData
{
    #region Init
    /// <summary>
    /// Gets the empty assembly.
    /// </summary>
    public static TrustedAssemblyData Empty { get; } = new();
    #endregion

    #region Properties
    /// <summary>
    /// Gets the name of the assembly, as referenced by the code base. The default is an empty string.
    /// </summary>
    public string Name { get; init => field = value ?? throw new ArgumentNullException(nameof(value)); } = string.Empty;

    /// <summary>
    /// Gets the version of the assembly referenced by the code base. The default is 0.0.
    /// </summary>
    public Version Version { get; init => field = value ?? throw new ArgumentNullException(nameof(value)); } = new(0, 0);

    /// <summary>
    /// Gets the version of the contracts used for the declarations of the assembly. The default is 0.0.
    /// </summary>
    public Version ContractVersion { get; init => field = value ?? throw new ArgumentNullException(nameof(value)); } = new(0, 0);
    #endregion
}
