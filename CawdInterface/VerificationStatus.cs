namespace CSharpV.Cawd.Interface;

/// <summary>
/// The outcome of the verification of a code base.
/// </summary>
public enum VerificationStatus
{
    /// <summary>
    /// The verification could not be completed for a reason unrelated to the code base. This is the default value.
    /// </summary>
    Failed = 0,

    /// <summary>
    /// The code base was verified, and no error was found.
    /// </summary>
    Verified = 1,

    /// <summary>
    /// The code base was verified, and errors were found.
    /// </summary>
    VerificationErrors = 2,

    /// <summary>
    /// The code base uses features that the translation doesn't support.
    /// </summary>
    Unsupported = 3,

    /// <summary>
    /// The code base could not be verified as sent.
    /// </summary>
    InvalidCodeBase = 4,
}
