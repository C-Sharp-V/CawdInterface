namespace CSharpV.Cawd.Interface.Test;

using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading;
using NUnit.Framework;

[TestFixture]
internal class CompilerLifeCycleTest
{
    // The tests below use a mutex of their own, since other processes can hold the compiler mutex while they run, such as concurrent test runs or a real compiler.
    [Test]
    public void TestMutex()
    {
        string BaseName = CreateMutexBaseName();
        bool IsOpenedBefore = CompilerLifeCycle.IsMutexOpenedWithOptions(BaseName);

        using Mutex FirstMutex = CompilerLifeCycle.CreateMutex(BaseName, out bool IsCreatedNew);
        bool IsOpenedWithOptions = CompilerLifeCycle.IsMutexOpenedWithOptions(BaseName);
        bool IsOpenedWithGlobalName = CompilerLifeCycle.IsMutexOpenedWithGlobalName(BaseName);

        using Mutex SecondMutex = CompilerLifeCycle.CreateMutex(BaseName, out bool IsSecondCreatedNew);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(IsOpenedBefore, Is.False);
        Assert.That(IsCreatedNew, Is.True);
        Assert.That(IsOpenedWithOptions, Is.True);
        Assert.That(IsOpenedWithGlobalName, Is.True);
        Assert.That(IsSecondCreatedNew, Is.False);

        FirstMutex.ReleaseMutex();
    }

    [Test]
    [SupportedOSPlatform("windows")]
    public void TestMutexAccessDenied()
    {
        // A mutex that the current user is not allowed to open.
        string BaseName = CreateMutexBaseName();
        using WindowsIdentity CurrentIdentity = WindowsIdentity.GetCurrent();
        SecurityIdentifier CurrentUser = CurrentIdentity.User ?? throw new InvalidOperationException("The current user has no security identifier.");
        MutexSecurity Security = new();
        Security.AddAccessRule(new MutexAccessRule(CurrentUser, MutexRights.Synchronize | MutexRights.Modify, AccessControlType.Deny));

        using Mutex DeniedMutex = MutexAcl.Create(initiallyOwned: false, $"Global\\{BaseName}", out bool IsCreatedNew, Security);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(IsCreatedNew, Is.True);
        Assert.That(CompilerLifeCycle.IsMutexOpenedWithGlobalName(BaseName), Is.True);
        Assert.That(CompilerLifeCycle.IsMutexOpenedWithOptions(BaseName), Is.True);
    }

    [Test]
    public void TestMutexNotOpened()
    {
        string BaseName = CreateMutexBaseName();

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(CompilerLifeCycle.IsMutexOpenedWithOptions(BaseName), Is.False);
        Assert.That(CompilerLifeCycle.IsMutexOpenedWithGlobalName(BaseName), Is.False);
    }

    [Test]
    [SupportedOSPlatform("windows")]
    public void TestMutexCurrentUserOnly()
    {
        string BaseName = CreateMutexBaseName();
        using WindowsIdentity CurrentIdentity = WindowsIdentity.GetCurrent();
        using Mutex CreatedMutex = CompilerLifeCycle.CreateMutex(BaseName, out _);

        AuthorizationRuleCollection RuleList = CreatedMutex.GetAccessControl().GetAccessRules(includeExplicit: true, includeInherited: true, typeof(SecurityIdentifier));
        CreatedMutex.ReleaseMutex();

        // Other identities, such as administrators, may only read the permissions.
        IdentityReference[] GrantedList = [.. RuleList.Cast<MutexAccessRule>()
                                                      .Where(rule => rule.AccessControlType == AccessControlType.Allow && (rule.MutexRights & ~MutexRights.ReadPermissions) != 0)
                                                      .Select(rule => rule.IdentityReference)];

        Assert.That(GrantedList, Is.EqualTo(new IdentityReference?[] { CurrentIdentity.User }));
    }

    [Test]
    public void TestMutexCheckClosesHandle()
    {
        string BaseName = CreateMutexBaseName();
        CreateAndCheckMutex(BaseName);

        // Once its creator has closed it, the mutex no longer exists, unless a check left a handle open.
        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(CompilerLifeCycle.IsMutexOpenedWithOptions(BaseName), Is.False);
        Assert.That(CompilerLifeCycle.IsMutexOpenedWithGlobalName(BaseName), Is.False);
    }

    [Test]
    public void TestCompilerMutex()
    {
        // While this process holds the compiler mutex, the compiler is seen as running, whatever other processes do.
        using Mutex CompilerMutex = CompilerLifeCycle.CreateCompilerMutex(out _);

        Assert.That(CompilerLifeCycle.IsCompilerRunning(), Is.True);
    }

    [Test]
    public void TestStartCompilerInvalidPath()
    {
        string NullPath = Sample.CreateNull<string>();

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(() => CompilerLifeCycle.StartCompiler(NullPath, 0, 0, 0), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("compilerPath"));
        Assert.That(() => CompilerLifeCycle.StartCompiler(string.Empty, 0, 0, 0), Throws.ArgumentException.With.Message.StartsWith("The compiler path is empty."));
    }

    [Test]
    public void TestStartCompiler()
    {
        // whoami rejects the compiler options and exits immediately.
        string CompilerPath = Path.Combine(Environment.SystemDirectory, "whoami.exe");

        Assert.That(() => CompilerLifeCycle.StartCompiler(CompilerPath, 1, 1, 1), Throws.Nothing);
    }

    [Test]
    public void TestStartCompilerWithoutDirectory()
        => Assert.That(() => CompilerLifeCycle.StartCompiler("whoami.exe", 0, 0, 0), Throws.Nothing);

    [Test]
    public void TestStartCompilerMissingDirectory()
    {
        string CompilerPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString(), "Compiler.exe");

        Assert.That(() => CompilerLifeCycle.StartCompiler(CompilerPath, 0, 0, 0), Throws.Nothing);
    }

    [Test]
    public void TestStartOnUnixWithoutShell()
    {
        // On Windows, the shell is not found, and StartCompiler ignores this exception.
        const string CompilerPath = "/opt/cawd/Compiler";

        Assert.That(() => CompilerLifeCycle.StartOnUnix(CompilerPath, " --pipe-count 1", workingDirectory: null)?.Dispose(), Throws.TypeOf<Win32Exception>());
    }

    [Test]
    public void TestCreateUnixStartInfo()
    {
        const string CompilerPath = "/opt/cawd dir/Compiler";
        const string WorkingDirectory = "/opt/cawd dir";
        const string Expected = """-c "if command -v setsid >/dev/null 2>&1; then setsid \"$0\" \"$@\" </dev/null >/dev/null 2>&1 & else set -m; \"$0\" \"$@\" </dev/null >/dev/null 2>&1 & fi" "/opt/cawd dir/Compiler" --pipe-count 1""";

        ProcessStartInfo StartInfo = CompilerLifeCycle.CreateUnixStartInfo(CompilerPath, " --pipe-count 1", WorkingDirectory);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(StartInfo.FileName, Is.EqualTo("/bin/sh"));
        Assert.That(StartInfo.Arguments, Is.EqualTo(Expected));
        Assert.That(StartInfo.WorkingDirectory, Is.EqualTo(WorkingDirectory));
        Assert.That(StartInfo.UseShellExecute, Is.False);
        Assert.That(StartInfo.CreateNoWindow, Is.True);
        Assert.That(StartInfo.RedirectStandardInput, Is.True);
        Assert.That(StartInfo.RedirectStandardOutput, Is.True);
        Assert.That(StartInfo.RedirectStandardError, Is.True);
    }

    [Test]
    public void TestCreateUnixStartInfoWithoutDirectory()
    {
        ProcessStartInfo StartInfo = CompilerLifeCycle.CreateUnixStartInfo("Compiler", string.Empty, workingDirectory: null);

        Assert.That(StartInfo.WorkingDirectory, Is.Empty);
    }

    [TestCase(16, 4, 30, " --pipe-count 16 --thread-count 4 --timeout 30")]
    [TestCase(1, 0, 0, " --pipe-count 1")]
    [TestCase(0, 2, -1, " --thread-count 2")]
    [TestCase(-1, 0, 5, " --timeout 5")]
    [TestCase(0, 0, 0, "")]
    public void TestGetCompilerArguments(int pipeCount, int threadCount, int timeout, string expected)
        => Assert.That(CompilerLifeCycle.GetCompilerArguments(pipeCount, threadCount, timeout), Is.EqualTo(expected));

    [TestCase("abc", "\"abc\"")]
    [TestCase("a b", "\"a b\"")]
    [TestCase("a\"b", "\"a\\\"b\"")]
    [TestCase("a\\b", "\"a\\b\"")]
    [TestCase("a\\\"b", "\"a\\\\\\\"b\"")]
    [TestCase("a\\", "\"a\\\\\"")]
    [TestCase("", "\"\"")]
    public void TestQuoteArgument(string argument, string expected)
        => Assert.That(CompilerLifeCycle.QuoteArgument(argument), Is.EqualTo(expected));

    private static string CreateMutexBaseName()
        => $"CawdInterfaceTest-{Guid.NewGuid():N}";

    private static void CreateAndCheckMutex(string baseName)
    {
        using Mutex CreatedMutex = CompilerLifeCycle.CreateMutex(baseName, out _);
        _ = CompilerLifeCycle.IsMutexOpenedWithOptions(baseName);
        _ = CompilerLifeCycle.IsMutexOpenedWithGlobalName(baseName);

        CreatedMutex.ReleaseMutex();
    }
}
