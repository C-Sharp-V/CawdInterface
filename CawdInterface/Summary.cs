namespace CSharpV.Cawd.Interface;

using System;
using System.Globalization;

/// <summary>
/// Generates and reads the summary of a verification, written to the trigger file of a code base.
/// </summary>
public static class Summary
{
    private const char Separator = ';';
    private const string TimestampFormat = "O";

    /// <summary>
    /// Generates the summary of a verification.
    /// </summary>
    /// <param name="compilationId">The compilation ID of the verified code base.</param>
    /// <returns>A string containing the compilation ID and the UTC time of the call.</returns>
    public static string GenerateSummary(long compilationId)
    {
        string Id = compilationId.ToString(CultureInfo.InvariantCulture);
        string Timestamp = DateTime.UtcNow.ToString(TimestampFormat, CultureInfo.InvariantCulture);

        return $"{Id}{Separator}{Timestamp}";
    }

    /// <summary>
    /// Parses the summary of a verification.
    /// </summary>
    /// <param name="content">The content to parse, read from a file.</param>
    /// <param name="compilationId">The compilation ID read from the content when the method returns <see langword="true"/>; otherwise, 0.</param>
    /// <param name="timestamp">The UTC time when the verification result was obtained, when the method returns <see langword="true"/>; otherwise, <see cref="DateTime.MinValue"/>.</param>
    /// <returns><see langword="true"/> if the content could be parsed; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="content"/> is <see langword="null"/>.</exception>
    public static bool TryParseSummary(string content, out long compilationId, out DateTime timestamp)
    {
        Argument.ThrowIfNull(content);

        compilationId = 0;
        timestamp = DateTime.MinValue;

        string[] PartList = content.Trim().Split(Separator);

        if (PartList.Length != 2 ||
            !long.TryParse(PartList[0], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long Id) ||
            !DateTime.TryParseExact(PartList[1], TimestampFormat, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime Timestamp) ||
            Timestamp.Kind != DateTimeKind.Utc)
        {
            return false;
        }

        compilationId = Id;
        timestamp = Timestamp;
        return true;
    }
}
