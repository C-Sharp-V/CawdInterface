namespace CSharpV.Cawd.Interface.Test;

using System;
using NUnit.Framework;

[TestFixture]
internal class SummaryTest
{
    [TestCase(Sample.CompilationId)]
    [TestCase(-5L)]
    [TestCase(0L)]
    public void TestRoundTrip(long compilationId)
    {
        DateTime Before = DateTime.UtcNow;
        string Summary = Interface.Summary.GenerateSummary(compilationId);
        DateTime After = DateTime.UtcNow;

        bool IsParsed = Interface.Summary.TryParseSummary(Summary, out long Id, out DateTime Timestamp);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(IsParsed, Is.True);
        Assert.That(Id, Is.EqualTo(compilationId));
        Assert.That(Timestamp, Is.InRange(Before, After));
        Assert.That(Timestamp.Kind, Is.EqualTo(DateTimeKind.Utc));
    }

    [Test]
    public void TestFullPrecision()
    {
        const string Content = "12;2026-11-20T10:11:12.1234567Z";
        DateTime Expected = new DateTime(2026, 11, 20, 10, 11, 12, DateTimeKind.Utc).AddTicks(1234567);

        bool IsParsed = Interface.Summary.TryParseSummary($"{Content}\r\n", out long Id, out DateTime Timestamp);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(IsParsed, Is.True);
        Assert.That(Id, Is.EqualTo(12));
        Assert.That(Timestamp, Is.EqualTo(Expected));
        Assert.That(Interface.Summary.GenerateSummary(12), Does.Match(@"^12;\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d\.\d{7}Z$"));
    }

    [TestCase("")]
    [TestCase("12")]
    [TestCase("12;2026-11-20T10:11:12.1234567Z;3")]
    [TestCase("x;2026-11-20T10:11:12.1234567Z")]
    [TestCase("12;2026-11-20")]
    [TestCase("12;2026-11-20T10:11:12.1234567")]
    [TestCase("12;2026-11-20T10:11:12.1234567+01:00")]
    public void TestInvalidContent(string content)
    {
        bool IsParsed = Interface.Summary.TryParseSummary(content, out long Id, out DateTime Timestamp);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(IsParsed, Is.False);
        Assert.That(Id, Is.Zero);
        Assert.That(Timestamp, Is.EqualTo(DateTime.MinValue));
    }

    [Test]
    public void TestNullContent()
    {
        string NullContent = Sample.CreateNull<string>();

        Assert.That(() => Interface.Summary.TryParseSummary(NullContent, out _, out _), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("content"));
    }
}
