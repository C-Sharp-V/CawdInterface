namespace CSharpV.Cawd.Interface;

using System;

/// <summary>
/// Contains the members required by the CAWD compiler to handle a request.
/// </summary>
public sealed record BufferBlock
{
    #region Init
    /// <summary>
    /// Gets the default request, with the version of the data exchange already filled.
    /// </summary>
    public static BufferBlock Default { get; } = new() { MajorVersion = 1, MinorVersion = 1 };
    #endregion

    #region Properties
    /// <summary>
    /// Gets the major number of the data exchange version. The default is 0.
    /// </summary>
    public int MajorVersion { get; init; }

    /// <summary>
    /// Gets the minor number of the data exchange version. The default is 0.
    /// </summary>
    public int MinorVersion { get; init; }

    /// <summary>
    /// Gets the compilation ID. The default is 0.
    /// </summary>
    public long CompilationId { get; init; }

    /// <summary>
    /// Gets the payload. The default is an empty array.
    /// </summary>
#pragma warning disable CA1819 // Properties should not return arrays: the specification defines the payload as an array of bytes.
    public byte[] Data { get; init => field = value ?? throw new ArgumentNullException(nameof(value)); } = [];
#pragma warning restore CA1819

    /// <summary>
    /// Gets a value indicating whether the version of the data exchange is compatible with that of <see cref="Default"/>.
    /// </summary>
    public bool IsSupported
        => MajorVersion == Default.MajorVersion && MinorVersion >= 0 && MinorVersion <= Default.MinorVersion;
    #endregion

    #region Equality
    /// <inheritdoc/>
    public bool Equals(BufferBlock? other)
        => other is not null &&
           MajorVersion == other.MajorVersion &&
           MinorVersion == other.MinorVersion &&
           CompilationId == other.CompilationId &&
           ValueEquality.AreEqual(Data, other.Data);

    /// <inheritdoc/>
    public override int GetHashCode()
        => ValueEquality.Combine(MajorVersion, MinorVersion, CompilationId.GetHashCode(), ValueEquality.GetHashCode(Data));
    #endregion
}
