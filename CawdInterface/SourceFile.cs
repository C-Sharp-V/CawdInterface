namespace CSharpV.Cawd.Interface;

using System;
using System.Diagnostics;

/// <summary>
/// Describes one syntax tree of a compilation.
/// </summary>
[DebuggerDisplay("{FilePath,nq}")]
public sealed record SourceFile
{
    #region Init
    /// <summary>
    /// Gets the empty source file.
    /// </summary>
    public static SourceFile Empty { get; } = new();
    #endregion

    #region Properties
    /// <summary>
    /// Gets the path of the syntax tree, as given by <c>SyntaxTree.FilePath</c>. The default is an empty string.
    /// </summary>
    public string FilePath { get; init => field = value ?? throw new ArgumentNullException(nameof(value)); } = string.Empty;

    /// <summary>
    /// Gets the content of the syntax tree, or <see langword="null"/> if the content is that of the saved file at <see cref="FilePath"/>. The default is <see langword="null"/>.
    /// </summary>
    public string? Text { get; init; }

    /// <summary>
    /// Gets the SHA-256 hash of the content, as seen by the client, computed with <see cref="ComputeChecksum"/>. The default is an empty array.
    /// </summary>
#pragma warning disable CA1819 // Properties should not return arrays: the specification defines the checksum as an array of bytes.
    public byte[] Checksum { get; init => field = value ?? throw new ArgumentNullException(nameof(value)); } = [];
#pragma warning restore CA1819
    #endregion

    /// <summary>
    /// Computes the checksum of the content of a syntax tree.
    /// </summary>
    /// <param name="text">The content of the syntax tree, as given by <c>SourceText.ToString()</c>.</param>
    /// <returns>The SHA-256 hash of <paramref name="text"/> encoded with UTF-8, without a byte order mark.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is <see langword="null"/>.</exception>
    public static byte[] ComputeChecksum(string text)
    {
        Argument.ThrowIfNull(text);

        return Hashing.Sha256(text);
    }

    #region Equality
    /// <inheritdoc/>
    public bool Equals(SourceFile? other)
        => other is not null &&
           FilePath == other.FilePath &&
           Text == other.Text &&
           ValueEquality.AreEqual(Checksum, other.Checksum);

    /// <inheritdoc/>
    public override int GetHashCode()
        => ValueEquality.Combine(ValueEquality.GetHashCode(FilePath),
                                 ValueEquality.GetHashCode(Text),
                                 ValueEquality.GetHashCode(Checksum));
    #endregion
}
