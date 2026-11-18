namespace CSharpV.Cawd.Interface;

using System;

/// <summary>
/// Provides the compilation ID of a project.
/// </summary>
public static class CompilationIdProvider
{
    private const long ReplacementId = 1;

    // The hash of empty strings: the first 8 bytes of the SHA-256 hash of the bytes 00 00, in little-endian order.
    private const long EmptyInputHash = unchecked((long)0xC685F224D296A296);

    /// <summary>
    /// Gets the compilation ID of a project. The result is never 0.
    /// </summary>
    /// <param name="projectPath">The full path of the project file.</param>
    /// <param name="intermediateOutputPath">The intermediate output path of the project.</param>
    /// <param name="clientName">The name of the caller.</param>
    /// <returns>The compilation ID.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="projectPath"/>, <paramref name="intermediateOutputPath"/> or <paramref name="clientName"/> is <see langword="null"/>.</exception>
    public static long GetCompilationId(string projectPath, string intermediateOutputPath, string clientName)
    {
        Argument.ThrowIfNull(projectPath);
        Argument.ThrowIfNull(intermediateOutputPath);
        Argument.ThrowIfNull(clientName);

        // The hash is combined with that of empty strings, so that empty strings, which never identify a real compilation, are the known input that gives 0.
        long Hash = LittleEndian.ReadInt64(Hashing.Sha256($"{projectPath}\0{intermediateOutputPath}\0{clientName}"), 0);
        long Id = Hash ^ EmptyInputHash;

        return Id != 0 ? Id : ReplacementId;
    }
}
