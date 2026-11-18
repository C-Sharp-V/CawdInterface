namespace CSharpV.Cawd.Interface;

using System;

/// <summary>
/// Provides methods to exchange data using pipes.
/// </summary>
public static partial class DataExchange
{
    private const int NotificationSize = 4;

    /// <summary>
    /// Encodes a notification.
    /// </summary>
    /// <param name="notification">The notification.</param>
    /// <returns>A new 4-byte buffer that contains the code of <paramref name="notification"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="notification"/> is <see cref="Notification.None"/> or is not defined by <see cref="Notification"/>.</exception>
    public static byte[] GetNotificationBytes(Notification notification)
    {
        if (!IsValidNotification(notification))
            throw new ArgumentOutOfRangeException(nameof(notification), notification, "The notification is None or is not defined.");

        byte[] Result = new byte[NotificationSize];
        LittleEndian.WriteInt32(Result, 0, (int)notification);

        return Result;
    }

    /// <summary>
    /// Decodes the notification in the first 4 bytes of a buffer.
    /// </summary>
    /// <param name="buffer">The buffer.</param>
    /// <param name="notification">The notification when the method returns <see langword="true"/>; otherwise, <see cref="Notification.None"/>.</param>
    /// <returns><see langword="true"/> if the code is that of a notification other than <see cref="Notification.None"/>; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="buffer"/> is <see langword="null"/>.</exception>
    public static bool TryGetNotification(byte[] buffer, out Notification notification)
    {
        Argument.ThrowIfNull(buffer);

        notification = Notification.None;

        if (buffer.Length < NotificationSize)
            return false;

        Notification Decoded = (Notification)LittleEndian.ReadInt32(buffer, 0);

        if (!IsValidNotification(Decoded))
            return false;

        notification = Decoded;
        return true;
    }

    private static bool IsValidNotification(Notification notification)
        => notification is Notification.Received or Notification.Rejected or Notification.Busy or Notification.Ready;
}
