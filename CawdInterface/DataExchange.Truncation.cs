namespace CSharpV.Cawd.Interface;

using System;
using System.Linq;

/// <content>
/// Shortens verification results that are too large to be sent.
/// </content>
public static partial class DataExchange
{
    private static VerificationResult TruncateToFit(VerificationResult verificationResult)
    {
        // The data is removed from the least to the most important for the user, keeping as much as possible of each member.
        VerificationResult Result = verificationResult with { IsTruncated = true };
        Result = Shorten(Result, Result.TrustedAssemblies.Length, (result, count) => result with { TrustedAssemblies = [.. result.TrustedAssemblies.Take(count)] });
        Result = Shorten(Result, Result.UnverifiedSymbols.Length, (result, count) => result with { UnverifiedSymbols = [.. result.UnverifiedSymbols.Take(count)] });
        Result = Shorten(Result, Result.Diagnostics.Length, (result, count) => result with { Diagnostics = [.. result.Diagnostics.Take(count)] });
        Result = Shorten(Result, Result.Message.Length, (result, count) => result with { Message = CutMessage(result.Message, count) });

        return Result;
    }

    private static VerificationResult Shorten(VerificationResult verificationResult, int count, Func<VerificationResult, int, VerificationResult> keep)
    {
        if (Fits(verificationResult))
            return verificationResult;

        VerificationResult Smallest = keep(verificationResult, 0);

        if (!Fits(Smallest))
            return Smallest;

        // Fits(keep(Low)) is true and Fits(keep(High)) is false.
        int Low = 0;
        int High = count;

        while (High - Low > 1)
        {
            int Middle = Low + ((High - Low) / 2);

            if (Fits(keep(verificationResult, Middle)))
                Low = Middle;
            else
                High = Middle;
        }

        return keep(verificationResult, Low);
    }

    private static bool Fits(VerificationResult verificationResult)
        => Fits(Serializer.SerializeVerificationResult(verificationResult));

    private static string CutMessage(string message, int length)
    {
        // Do not separate the two halves of a surrogate pair.
        int LengthWithoutLastCharacter = length - 1;
        int ShortenedLength = length > 0 && char.IsHighSurrogate(message[LengthWithoutLastCharacter]) ? LengthWithoutLastCharacter : length;

        return message[..ShortenedLength];
    }
}
