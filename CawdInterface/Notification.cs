namespace CSharpV.Cawd.Interface;

/// <summary>
/// The notifications the CAWD compiler sends to its clients.
/// </summary>
public enum Notification
{
    /// <summary>
    /// The absence of a valid notification. It is never sent.
    /// </summary>
    None = 0,

    /// <summary>
    /// The request was received.
    /// </summary>
    Received = 1,

    /// <summary>
    /// The request was rejected.
    /// </summary>
    Rejected = 2,

    /// <summary>
    /// The verification is in progress.
    /// </summary>
    Busy = 3,

    /// <summary>
    /// The result of the verification follows.
    /// </summary>
    Ready = 4,
}
