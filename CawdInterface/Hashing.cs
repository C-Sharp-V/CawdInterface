namespace CSharpV.Cawd.Interface;

using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

/// <summary>
/// Computes the hashes used by the interface, with the same result in .NET 10 and .NET Standard 2.0.
/// </summary>
internal static class Hashing
{
    /// <summary>
    /// The number of bytes kept when a hash is truncated.
    /// </summary>
    public const int TruncatedSize = 8;

    /// <summary>
    /// Gets the SHA-256 hash of a text encoded with UTF-8, without a byte order mark.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The hash.</returns>
    public static byte[] Sha256(string text)
    {
        byte[] Bytes = Encoding.UTF8.GetBytes(text);
#if NET
        return SHA256.HashData(Bytes);
#else
        using SHA256 Algorithm = SHA256.Create();
        return Algorithm.ComputeHash(Bytes);
#endif
    }

    /// <summary>
    /// Gets the name obtained by hashing a GUID string and the session user name.
    /// </summary>
    /// <param name="guid">The GUID string.</param>
    /// <returns>The first bytes of the hash, as a string in upper-case hex format.</returns>
    public static string GetUserHashName(string guid)
    {
        byte[] Hash = Sha256($"{guid}-{Environment.UserName}");
        StringBuilder Builder = new();

        for (int i = 0; i < TruncatedSize; i++)
            _ = Builder.Append(Hash[i].ToString("X2", CultureInfo.InvariantCulture));

        return Builder.ToString();
    }
}
