namespace CSharpV.Cawd.Interface.Test;

using System;
using System.IO;
using System.Linq;
using NUnit.Framework;

[TestFixture]
internal class DataExchangeTest
{
    private const int MaxContentLength = Constants.MaxFrameSize - Constants.FrameHeaderSize;

    [TestCase(0, false, true)]
    [TestCase(Constants.PipeSize, false, true)]
    [TestCase(MaxContentLength, false, true)]
    [TestCase(MaxContentLength + 1, false, false)]
    [TestCase(int.MaxValue, false, false)]
    [TestCase(-1, false, false)]
    [TestCase(15, true, false)]
    [TestCase(16, true, true)]
    [TestCase(Constants.PipeSize, true, true)]
    [TestCase(MaxContentLength, true, true)]
    [TestCase(MaxContentLength + 1, true, false)]
    public void TestTryGetFrameLength(int frameLength, bool isRequest, bool expected)
    {
        byte[] Header = BitConverter.GetBytes(frameLength);

        bool IsValid = DataExchange.TryGetFrameLength(Header, isRequest, out int Length);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(IsValid, Is.EqualTo(expected));
        Assert.That(Length, Is.EqualTo(expected ? frameLength : 0));
    }

    [Test]
    public void TestTryGetFrameLengthShortHeader()
    {
        bool IsValid = DataExchange.TryGetFrameLength([16, 0, 0], isRequest: true, out int Length);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(IsValid, Is.False);
        Assert.That(Length, Is.Zero);
    }

    [Test]
    public void TestGetBufferBlockBytes()
    {
        BufferBlock BufferBlock = BufferBlock.Default with { CompilationId = Sample.CompilationId, Data = [0xAA, 0xBB] };
        byte[] Expected =
        [
            18, 0, 0, 0,
            1, 0, 0, 0,
            1, 0, 0, 0,
            0xEF, 0xCD, 0xAB, 0x89, 0x67, 0x45, 0x23, 0x01,
            0xAA, 0xBB,
        ];

        byte[] Frame = DataExchange.GetBufferBlockBytes(BufferBlock);

        Assert.That(Frame, Is.EqualTo(Expected));
    }

    [Test]
    public void TestGetBufferBlockBytesVersion()
    {
        BufferBlock BufferBlock = new() { MajorVersion = 2, MinorVersion = 3, CompilationId = 4 };
        byte[] Expected =
        [
            16, 0, 0, 0,
            2, 0, 0, 0,
            3, 0, 0, 0,
            4, 0, 0, 0, 0, 0, 0, 0,
        ];

        byte[] Frame = DataExchange.GetBufferBlockBytes(BufferBlock);

        Assert.That(Frame, Is.EqualTo(Expected));
    }

    [Test]
    public void TestBufferBlockRoundTrip()
    {
        BufferBlock BufferBlock = BufferBlock.Default with { CompilationId = Sample.CompilationId, Data = Serializer.SerializeCodeBase(Sample.CreateCodeBase()) };

        BufferBlock Read = DataExchange.ToBufferBlock(DataExchange.GetBufferBlockBytes(BufferBlock));

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Read, Is.EqualTo(BufferBlock));
        Assert.That(Read.IsSupported, Is.True);
    }

    [Test]
    public void TestBufferBlockEmptyData()
    {
        BufferBlock BufferBlock = BufferBlock.Default with { CompilationId = Sample.CompilationId };

        BufferBlock Read = DataExchange.ToBufferBlock(DataExchange.GetBufferBlockBytes(BufferBlock));

        Assert.That(Read, Is.EqualTo(BufferBlock));
    }

    [Test]
    public void TestBufferBlockLargerThanPipe()
    {
        BufferBlock BufferBlock = BufferBlock.Default with { CompilationId = Sample.CompilationId, Data = new byte[Constants.PipeSize * 3] };

        byte[] Frame = DataExchange.GetBufferBlockBytes(BufferBlock);
        BufferBlock Read = DataExchange.ToBufferBlock(Frame);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Frame, Has.Length.GreaterThan(Constants.PipeSize));
        Assert.That(Read, Is.EqualTo(BufferBlock));
    }

    [Test]
    public void TestBufferBlockOfMaxFrameSize()
    {
        const int DataLength = 10;
        const int MaxFrameSize = Constants.RequestHeaderSize + DataLength;

        BufferBlock BufferBlock = BufferBlock.Default with { Data = new byte[DataLength] };

        byte[] Frame = DataExchange.GetBufferBlockBytes(BufferBlock, MaxFrameSize);

        Assert.That(Frame, Has.Length.EqualTo(MaxFrameSize));
    }

    [Test]
    public void TestBufferBlockLargerThanMaxFrameSize()
    {
        const int DataLength = 10;
        const int MaxFrameSize = Constants.RequestHeaderSize + DataLength - 1;

        BufferBlock BufferBlock = BufferBlock.Default with { Data = new byte[DataLength] };

        Assert.That(() => DataExchange.GetBufferBlockBytes(BufferBlock, MaxFrameSize), Throws.ArgumentException.With.Message.StartsWith("The frame of the request would be larger than MaxFrameSize.").And.Property(nameof(ArgumentException.ParamName)).EqualTo("bufferBlock"));
    }

    [Test]
    public void TestTryGetRequestHeader()
    {
        BufferBlock BufferBlock = BufferBlock.Default with { CompilationId = Sample.CompilationId, Data = [0xAA, 0xBB, 0xCC] };
        byte[] Frame = DataExchange.GetBufferBlockBytes(BufferBlock);

        bool IsValid = DataExchange.TryGetRequestHeader(Frame[..Constants.RequestHeaderSize], out BufferBlock Header, out int DataLength);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(IsValid, Is.True);
        Assert.That(Header, Is.EqualTo(BufferBlock with { Data = [] }));
        Assert.That(DataLength, Is.EqualTo(3));
        Assert.That(Header with { Data = Frame[Constants.RequestHeaderSize..] }, Is.EqualTo(BufferBlock));
    }

    [Test]
    public void TestTryGetRequestHeaderIgnoresData()
    {
        BufferBlock BufferBlock = new() { MajorVersion = 2, MinorVersion = 3, CompilationId = 4, Data = [1, 2] };

        bool IsValid = DataExchange.TryGetRequestHeader(DataExchange.GetBufferBlockBytes(BufferBlock), out BufferBlock Header, out int DataLength);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(IsValid, Is.True);
        Assert.That(Header, Is.EqualTo(BufferBlock with { Data = [] }));
        Assert.That(Header.IsSupported, Is.False);
        Assert.That(DataLength, Is.EqualTo(2));
    }

    [Test]
    public void TestTryGetRequestHeaderInvalid()
    {
        byte[] Frame = DataExchange.GetBufferBlockBytes(BufferBlock.Default with { CompilationId = Sample.CompilationId });
        byte[] InvalidLength = [.. BitConverter.GetBytes(15), .. Frame[Constants.FrameHeaderSize..]];

        using IDisposable Scope = Assert.EnterMultipleScope();
        AssertInvalidRequestHeader(Frame[..^1]);
        AssertInvalidRequestHeader(InvalidLength);
        AssertInvalidRequestHeader([]);
    }

    [Test]
    public void TestToBufferBlockInvalidFrame()
    {
        byte[] Frame = DataExchange.GetBufferBlockBytes(BufferBlock.Default with { Data = [1, 2, 3] });
        byte[] TooShortHeader = [16, 0];
        byte[] TooShortContent = [.. BitConverter.GetBytes(15), .. new byte[15]];

        using IDisposable Scope = Assert.EnterMultipleScope();
        AssertInvalidBufferBlock(DataExchange.ToBufferBlock(Frame[..^1]));
        AssertInvalidBufferBlock(DataExchange.ToBufferBlock(Sample.Concat(Frame, [0])));
        AssertInvalidBufferBlock(DataExchange.ToBufferBlock(TooShortHeader));
        AssertInvalidBufferBlock(DataExchange.ToBufferBlock(TooShortContent));
    }

    [Test]
    public void TestVerificationResultRoundTrip()
    {
        VerificationResult VerificationResult = Sample.CreateVerificationResult();

        byte[] Frame = DataExchange.GetVerificationResultBytes(VerificationResult, truncate: true);
        VerificationResult Read = DataExchange.ToVerificationResult(Frame);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Read, Is.EqualTo(VerificationResult));
        Assert.That(BitConverter.ToInt32(Frame, 0), Is.EqualTo(Frame.Length - Constants.FrameHeaderSize));
    }

    [Test]
    public void TestToVerificationResultInvalidFrame()
    {
        byte[] Frame = DataExchange.GetVerificationResultBytes(Sample.CreateVerificationResult(), truncate: false);

        VerificationResult Read = DataExchange.ToVerificationResult(Frame[..^1]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Read.CompilationId, Is.Zero);
        Assert.That(Read.Status, Is.EqualTo(VerificationStatus.Failed));
        Assert.That(DataExchange.ToVerificationResult([1, 0]).Status, Is.EqualTo(VerificationStatus.Failed));
    }

    [Test]
    public void TestToVerificationResultInvalidContent()
    {
        byte[] Frame = [2, 0, 0, 0, 1, 0];

        Assert.That(() => DataExchange.ToVerificationResult(Frame), Throws.TypeOf<InvalidDataException>());
    }

    [Test]
    public void TestTruncateDiagnostics()
    {
        VerificationResult VerificationResult = Sample.CreateVerificationResult() with
        {
            IsTruncated = false,
            Diagnostics = [.. Enumerable.Repeat(Sample.CreateDiagnostic(), 2000)],
            UnverifiedSymbols = [.. Enumerable.Repeat(Sample.CreateUnverifiedSymbol(), 100)],
            TrustedAssemblies = [.. Enumerable.Repeat(Sample.CreateTrustedAssembly(), 100)],
        };

        byte[] Untruncated = DataExchange.GetVerificationResultBytes(VerificationResult, truncate: false);
        byte[] Frame = DataExchange.GetVerificationResultBytes(VerificationResult, truncate: true);
        VerificationResult Read = DataExchange.ToVerificationResult(Frame);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Untruncated, Has.Length.GreaterThan(Constants.PipeSize));
        Assert.That(DataExchange.ToVerificationResult(Untruncated), Is.EqualTo(VerificationResult));
        Assert.That(Frame, Has.Length.LessThanOrEqualTo(Constants.PipeSize));
        Assert.That(Read.IsTruncated, Is.True);
        Assert.That(Read.CompilationId, Is.EqualTo(Sample.CompilationId));
        Assert.That(Read.Status, Is.EqualTo(VerificationStatus.VerificationErrors));
        Assert.That(Read.Message, Is.EqualTo(Sample.Message));
        Assert.That(Read.TrustedAssemblies, Is.Empty);
        Assert.That(Read.UnverifiedSymbols, Is.Empty);
        Assert.That(Read.Diagnostics, Has.Length.InRange(1, 1999));
        Assert.That(DataExchange.GetVerificationResultBytes(Read with { Diagnostics = Read.Diagnostics.Add(Sample.CreateDiagnostic()) }, truncate: false), Has.Length.GreaterThan(Constants.PipeSize));
        Assert.That(VerificationResult.IsTruncated, Is.False);
        Assert.That(VerificationResult.Diagnostics, Has.Length.EqualTo(2000));
    }

    [Test]
    public void TestTruncateTrustedAssemblies()
    {
        VerificationResult VerificationResult = Sample.CreateVerificationResult() with
        {
            TrustedAssemblies = [.. Enumerable.Repeat(Sample.CreateTrustedAssembly(), 3000)],
        };

        VerificationResult Read = DataExchange.ToVerificationResult(DataExchange.GetVerificationResultBytes(VerificationResult, truncate: true));

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Read.IsTruncated, Is.True);
        Assert.That(Read.Diagnostics, Is.EqualTo(VerificationResult.Diagnostics));
        Assert.That(Read.UnverifiedSymbols, Is.EqualTo(VerificationResult.UnverifiedSymbols));
        Assert.That(Read.TrustedAssemblies, Has.Length.InRange(1, 2999));
    }

    [Test]
    public void TestTruncateUnverifiedSymbols()
    {
        VerificationResult VerificationResult = Sample.CreateVerificationResult() with
        {
            UnverifiedSymbols = [.. Enumerable.Repeat(Sample.CreateUnverifiedSymbol(), 3000)],
        };

        VerificationResult Read = DataExchange.ToVerificationResult(DataExchange.GetVerificationResultBytes(VerificationResult, truncate: true));

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Read.IsTruncated, Is.True);
        Assert.That(Read.Diagnostics, Is.EqualTo(VerificationResult.Diagnostics));
        Assert.That(Read.TrustedAssemblies, Is.Empty);
        Assert.That(Read.UnverifiedSymbols, Has.Length.InRange(1, 2999));
    }

    [TestCase("x")]
    [TestCase("\U0001F600")]
    public void TestTruncateMessage(string pattern)
    {
        string Message = string.Concat(Enumerable.Repeat(pattern, Constants.PipeSize));
        VerificationResult VerificationResult = Sample.CreateVerificationResult() with { Status = VerificationStatus.Failed, Message = Message };

        byte[] Frame = DataExchange.GetVerificationResultBytes(VerificationResult, truncate: true);
        VerificationResult Read = DataExchange.ToVerificationResult(Frame);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Frame, Has.Length.LessThanOrEqualTo(Constants.PipeSize));
        Assert.That(Read.IsTruncated, Is.True);
        Assert.That(Read.Status, Is.EqualTo(VerificationStatus.Failed));
        Assert.That(Read.Diagnostics, Is.Empty);
        Assert.That(Read.Message, Is.Not.Empty);
        Assert.That(Message, Does.StartWith(Read.Message));
        Assert.That(char.IsHighSurrogate(Read.Message[^1]), Is.False);
    }

    // Surrogate pairs separated by another character, with a shift so that one of the cases cuts the message right after a high surrogate.
    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    public void TestTruncateMixedMessage(int shift)
    {
        string Message = new string('a', shift) + string.Concat(Enumerable.Repeat("x\U0001F600", Constants.PipeSize));
        VerificationResult VerificationResult = Sample.CreateVerificationResult() with { Message = Message };

        byte[] Frame = DataExchange.GetVerificationResultBytes(VerificationResult, truncate: true);
        VerificationResult Read = DataExchange.ToVerificationResult(Frame);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Frame, Has.Length.LessThanOrEqualTo(Constants.PipeSize));
        Assert.That(Read.Message, Is.Not.Empty);
        Assert.That(Message, Does.StartWith(Read.Message).Using(StringComparison.Ordinal));
    }

    [Test]
    public void TestFrameOfPipeSize()
    {
        // A message that makes the frame exactly as large as a pipe, which fits without truncation.
        VerificationResult Empty = Sample.CreateVerificationResult() with { IsTruncated = false, Message = string.Empty };
        int MessageLength = Constants.PipeSize - DataExchange.GetVerificationResultBytes(Empty, truncate: false).Length;
        VerificationResult VerificationResult = Empty with { Message = new string('x', MessageLength) };

        byte[] Frame = DataExchange.GetVerificationResultBytes(VerificationResult, truncate: true);
        VerificationResult Read = DataExchange.ToVerificationResult(Frame);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Frame, Has.Length.EqualTo(Constants.PipeSize));
        Assert.That(Read, Is.EqualTo(VerificationResult));
    }

    [Test]
    public void TestVerificationResultOfMaxFrameSize()
    {
        VerificationResult VerificationResult = Sample.CreateVerificationResult();
        int MaxFrameSize = DataExchange.GetVerificationResultBytes(VerificationResult, truncate: false).Length;

        byte[] Frame = DataExchange.GetVerificationResultBytes(VerificationResult, truncate: false, MaxFrameSize);

        Assert.That(Frame, Has.Length.EqualTo(MaxFrameSize));
    }

    [Test]
    public void TestVerificationResultLargerThanMaxFrameSize()
    {
        VerificationResult VerificationResult = Sample.CreateVerificationResult();
        int MaxFrameSize = DataExchange.GetVerificationResultBytes(VerificationResult, truncate: false).Length - 1;

        Assert.That(() => DataExchange.GetVerificationResultBytes(VerificationResult, truncate: false, MaxFrameSize), Throws.ArgumentException.With.Message.StartsWith("The frame of the verification result would be larger than MaxFrameSize.").And.Property(nameof(ArgumentException.ParamName)).EqualTo("verificationResult"));
    }

    [Test]
    public void TestNoTruncationNeeded()
    {
        VerificationResult VerificationResult = Sample.CreateVerificationResult() with { IsTruncated = false };

        VerificationResult Read = DataExchange.ToVerificationResult(DataExchange.GetVerificationResultBytes(VerificationResult, truncate: true));

        Assert.That(Read, Is.EqualTo(VerificationResult));
    }

    [Test]
    public void TestNullArguments()
    {
        byte[] NullBuffer = Sample.CreateNull<byte[]>();

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(() => DataExchange.TryGetFrameLength(NullBuffer, isRequest: true, out _), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("header"));
        Assert.That(() => DataExchange.GetBufferBlockBytes(Sample.CreateNull<BufferBlock>()), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("bufferBlock"));
        Assert.That(() => DataExchange.ToBufferBlock(NullBuffer), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("buffer"));
        Assert.That(() => DataExchange.TryGetRequestHeader(NullBuffer, out _, out _), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("header"));
        Assert.That(() => DataExchange.GetVerificationResultBytes(Sample.CreateNull<VerificationResult>(), truncate: true), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("verificationResult"));
        Assert.That(() => DataExchange.ToVerificationResult(NullBuffer), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("buffer"));
        Assert.That(() => DataExchange.TryGetNotification(NullBuffer, out _), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("buffer"));
    }

    [TestCase(Notification.Received, new byte[] { 1, 0, 0, 0 })]
    [TestCase(Notification.Rejected, new byte[] { 2, 0, 0, 0 })]
    [TestCase(Notification.Busy, new byte[] { 3, 0, 0, 0 })]
    [TestCase(Notification.Ready, new byte[] { 4, 0, 0, 0 })]
    public void TestNotificationRoundTrip(Notification notification, byte[] expected)
    {
        byte[] Bytes = DataExchange.GetNotificationBytes(notification);
        bool IsValid = DataExchange.TryGetNotification(Bytes, out Notification Read);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Bytes, Is.EqualTo(expected));
        Assert.That(IsValid, Is.True);
        Assert.That(Read, Is.EqualTo(notification));
    }

    [TestCase(Notification.None)]
    [TestCase((Notification)5)]
    [TestCase((Notification)(-1))]
    public void TestGetNotificationBytesInvalid(Notification notification)
        => Assert.That(() => DataExchange.GetNotificationBytes(notification), Throws.TypeOf<ArgumentOutOfRangeException>().With.Message.StartsWith("The notification is None or is not defined.").And.Property(nameof(ArgumentException.ParamName)).EqualTo("notification"));

    [TestCase(new byte[] { 0, 0, 0, 0 })]
    [TestCase(new byte[] { 5, 0, 0, 0 })]
    [TestCase(new byte[] { 1, 0, 0, 1 })]
    [TestCase(new byte[] { 1, 0, 0 })]
    [TestCase(new byte[] { })]
    public void TestTryGetNotificationInvalid(byte[] buffer)
    {
        bool IsValid = DataExchange.TryGetNotification(buffer, out Notification Read);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(IsValid, Is.False);
        Assert.That(Read, Is.EqualTo(Notification.None));
    }

    [Test]
    public void TestTryGetNotificationLongerBuffer()
    {
        bool IsValid = DataExchange.TryGetNotification([4, 0, 0, 0, 9, 9], out Notification Read);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(IsValid, Is.True);
        Assert.That(Read, Is.EqualTo(Notification.Ready));
    }

    private static void AssertInvalidRequestHeader(byte[] header)
    {
        bool IsValid = DataExchange.TryGetRequestHeader(header, out BufferBlock Header, out int DataLength);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(IsValid, Is.False);
        Assert.That(DataLength, Is.Zero);
        AssertInvalidBufferBlock(Header);
    }

    private static void AssertInvalidBufferBlock(BufferBlock bufferBlock)
    {
        Assert.That(bufferBlock, Is.EqualTo(new BufferBlock()));
        Assert.That(bufferBlock.IsSupported, Is.False);
    }
}
