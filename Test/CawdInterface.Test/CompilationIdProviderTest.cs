namespace CSharpV.Cawd.Interface.Test;

using System;
using NUnit.Framework;

[TestFixture]
internal class CompilationIdProviderTest
{
    private const string ProjectPath = @"C:\Project\Project.csproj";
    private const string IntermediateOutputPath = @"obj\x64\Debug\net10.0\";
    private const string Builder = "builder";
    private const string Analyzer = "analyzer";

    [Test]
    public void TestSameArguments()
    {
        long First = CompilationIdProvider.GetCompilationId(ProjectPath, IntermediateOutputPath, Builder);
        long Second = CompilationIdProvider.GetCompilationId(ProjectPath, IntermediateOutputPath, Builder);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(First, Is.EqualTo(Second));
        Assert.That(First, Is.Not.Zero);
    }

    [Test]
    public void TestDifferentClients()
    {
        long BuilderId = CompilationIdProvider.GetCompilationId(ProjectPath, IntermediateOutputPath, Builder);
        long AnalyzerId = CompilationIdProvider.GetCompilationId(ProjectPath, IntermediateOutputPath, Analyzer);

        Assert.That(BuilderId, Is.Not.EqualTo(AnalyzerId));
    }

    [Test]
    public void TestSeparator()
    {
        long First = CompilationIdProvider.GetCompilationId("ab", "c", Builder);
        long Second = CompilationIdProvider.GetCompilationId("a", "bc", Builder);

        Assert.That(First, Is.Not.EqualTo(Second));
    }

    [Test]
    public void TestEmptyArguments()
    {
        // Empty strings are the input whose hash is 0, so the ID is replaced.
        long Id = CompilationIdProvider.GetCompilationId(string.Empty, string.Empty, string.Empty);

        Assert.That(Id, Is.EqualTo(1));
    }

    [Test]
    public void TestNullArguments()
    {
        string NullString = Sample.CreateNull<string>();

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(() => CompilationIdProvider.GetCompilationId(NullString, IntermediateOutputPath, Builder), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("projectPath"));
        Assert.That(() => CompilationIdProvider.GetCompilationId(ProjectPath, NullString, Builder), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("intermediateOutputPath"));
        Assert.That(() => CompilationIdProvider.GetCompilationId(ProjectPath, IntermediateOutputPath, NullString), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("clientName"));
    }
}
