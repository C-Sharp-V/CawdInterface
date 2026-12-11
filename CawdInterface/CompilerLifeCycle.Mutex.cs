namespace CSharpV.Cawd.Interface;

using System;
using System.Threading;

/// <content>
/// Creates the mutex held by the CAWD compiler and uses it to check whether the compiler is running.
/// </content>
public static partial class CompilerLifeCycle
{
    private const string MutexGuid = "C0E1B6A2-3F4D-4E8B-9A71-2D5C6F8E9B13";
    private const string GlobalPrefix = "Global\\";

    /// <summary>
    /// Gets the base name of the compiler mutex.
    /// </summary>
    internal static string MutexBaseName => Hashing.GetUserHashName(MutexGuid);

#if NET
    /// <summary>
    /// Creates the mutex of the CAWD compiler, initially owned by the calling thread.
    /// </summary>
    /// <param name="createdNew"><see langword="true"/> if the mutex was created, indicating no other instance is running; <see langword="false"/> if the mutex already exists.</param>
    /// <returns>The mutex.</returns>
    public static Mutex CreateCompilerMutex(out bool createdNew)
        => CreateMutex(MutexBaseName, out createdNew);
#endif

    /// <summary>
    /// Checks whether the CAWD compiler is running, by trying to open its mutex.
    /// </summary>
    /// <returns><see langword="true"/> if the compiler is running; otherwise, <see langword="false"/>.</returns>
    public static bool IsCompilerRunning()
#if NET
        => IsMutexOpenedWithOptions(MutexBaseName);
#else
        => IsMutexOpenedWithGlobalName(MutexBaseName);
#endif

#if NET
    /// <summary>
    /// Gets the options of the compiler mutex: current user only, any session.
    /// </summary>
    internal static NamedWaitHandleOptions MutexOptions => new() { CurrentUserOnly = true, CurrentSessionOnly = false };

    /// <summary>
    /// Creates a mutex the way the compiler mutex is created, initially owned by the calling thread.
    /// </summary>
    /// <param name="baseName">The base name of the mutex.</param>
    /// <param name="createdNew"><see langword="true"/> if the mutex was created; <see langword="false"/> if the mutex already exists.</param>
    /// <returns>The mutex.</returns>
    internal static Mutex CreateMutex(string baseName, out bool createdNew)
        => new(initiallyOwned: true, baseName, MutexOptions, out createdNew);

    /// <summary>
    /// Checks whether a mutex exists, as the .NET 10 target does for the compiler mutex.
    /// </summary>
    /// <param name="baseName">The base name of the mutex.</param>
    /// <returns><see langword="true"/> if the mutex exists; otherwise, <see langword="false"/>.</returns>
    internal static bool IsMutexOpenedWithOptions(string baseName)
        => IsMutexOpened(() => (Mutex.TryOpenExisting(baseName, MutexOptions, out Mutex? Opened), Opened));
#endif

    /// <summary>
    /// Checks whether a mutex exists, as the .NET Standard 2.0 target does for the compiler mutex.
    /// </summary>
    /// <param name="baseName">The base name of the mutex.</param>
    /// <returns><see langword="true"/> if the mutex exists; otherwise, <see langword="false"/>.</returns>
    internal static bool IsMutexOpenedWithGlobalName(string baseName)
        => IsMutexOpened(() => (Mutex.TryOpenExisting($"{GlobalPrefix}{baseName}", out Mutex? Opened), Opened));

    private static bool IsMutexOpened(Func<(bool IsOpened, Mutex? Opened)> tryOpen)
    {
        try
        {
            (bool IsOpened, Mutex? Opened) = tryOpen();
            Opened?.Dispose();

            return IsOpened;
        }
        catch (UnauthorizedAccessException)
        {
            // The mutex exists, but was created with access rights that prevent this process from opening it.
            return true;
        }
    }
}
