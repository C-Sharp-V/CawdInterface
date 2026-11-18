namespace CSharpV.Cawd.Interface.Test;

using System;
using System.Collections.Immutable;
using System.Security.Cryptography;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;

[TestFixture]
internal class RecordTest
{
    private const string Other = "Other";

    [Test]
    public void TestCodeBaseEquality()
    {
        CodeBase Value = Sample.CreateCodeBase();

        AssertValueEquality(
            Sample.CreateCodeBase,
            Value with { TriggerFilePath = Other },
            Value with { Projects = [Value.Projects[0]] },
            Value with { SymbolIds = [] });
    }

    [Test]
    public void TestProjectDataEquality()
    {
        ProjectData Value = Sample.CreateProject([]);

        AssertValueEquality(
            () => Sample.CreateProject([]),
            Value with { ProjectFilePath = Other },
            Value with { AssemblyName = Other },
            Value with { SourceFiles = [] },
            Value with { MetadataReferences = [] },
            Value with { ProjectReferences = [ProjectReferenceData.Empty] },
            Value with { ParseOptions = ParseOptionsData.Empty },
            Value with { CompilationOptions = CompilationOptionsData.Empty });
    }

    [Test]
    public void TestSourceFileEquality()
    {
        SourceFile Value = CreateSourceFile();

        AssertValueEquality(
            CreateSourceFile,
            Value with { FilePath = Other },
            Value with { Text = null },
            Value with { Checksum = [1] });
    }

    [Test]
    public void TestMetadataReferenceDataEquality()
    {
        MetadataReferenceData Value = Sample.CreateProject([]).MetadataReferences[0];

        AssertValueEquality(
            () => Sample.CreateProject([]).MetadataReferences[0],
            Value with { FilePath = Other },
            Value with { Aliases = [Other] },
            Value with { EmbedInteropTypes = false });
    }

    [Test]
    public void TestProjectReferenceDataEquality()
    {
        ProjectReferenceData Value = CreateProjectReference();

        AssertValueEquality(
            CreateProjectReference,
            Value with { ProjectIndex = 2 },
            Value with { Aliases = [] });
    }

    [Test]
    public void TestParseOptionsDataEquality()
    {
        ParseOptionsData Value = Sample.CreateProject([]).ParseOptions;

        AssertValueEquality(
            () => Sample.CreateProject([]).ParseOptions,
            Value with { LanguageVersion = LanguageVersion.CSharp7 },
            Value with { PreprocessorSymbols = [] },
            Value with { DocumentationMode = DocumentationMode.None },
            Value with { Features = [] },
            Value with { Features = Value.Features.SetItem(Sample.FeatureKey, Other) },
            Value with { Features = Value.Features.Remove(Sample.FeatureKey).Add(Other, Sample.FeatureValue) });
    }

    [Test]
    public void TestCompilationOptionsDataEquality()
    {
        CompilationOptionsData Value = Sample.CreateProject([]).CompilationOptions;

        AssertValueEquality(
            () => Sample.CreateProject([]).CompilationOptions,
            Value with { OutputKind = OutputKind.ConsoleApplication },
            Value with { NullableContextOptions = NullableContextOptions.Disable },
            Value with { AllowUnsafe = false },
            Value with { CheckOverflow = false },
            Value with { Platform = Platform.AnyCpu },
            Value with { GeneralDiagnosticOption = ReportDiagnostic.Default },
            Value with { SpecificDiagnosticOptions = [] });
    }

    [Test]
    public void TestVerificationResultEquality()
    {
        VerificationResult Value = Sample.CreateVerificationResult();

        AssertValueEquality(
            Sample.CreateVerificationResult,
            Value with { CompilationId = 1 },
            Value with { Status = VerificationStatus.Verified },
            Value with { Message = Other },
            Value with { Diagnostics = [] },
            Value with { UnverifiedSymbols = [] },
            Value with { TrustedAssemblies = [] },
            Value with { IsTruncated = false });
    }

    [Test]
    public void TestVerificationDiagnosticEquality()
    {
        VerificationDiagnostic Value = Sample.CreateDiagnostic();

        AssertValueEquality(
            Sample.CreateDiagnostic,
            Value with { Id = Other },
            Value with { Severity = DiagnosticSeverity.Warning },
            Value with { Message = Other },
            Value with { Location = SourceSpan.Empty },
            Value with { RelatedLocations = [] });
    }

    [Test]
    public void TestBufferBlockEquality()
    {
        BufferBlock Value = CreateBufferBlock();

        AssertValueEquality(
            CreateBufferBlock,
            Value with { MajorVersion = 2 },
            Value with { MinorVersion = 1 },
            Value with { CompilationId = 1 },
            Value with { Data = [1, 2] });
    }

    [Test]
    public void TestDefaultArrays()
    {
        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(new CodeBase() { Projects = default }.Projects, Is.Empty);
        Assert.That(new CodeBase() { SymbolIds = default }.SymbolIds, Is.Empty);
        Assert.That(new ProjectData() { SourceFiles = default }.SourceFiles, Is.Empty);
        Assert.That(new ProjectData() { MetadataReferences = default }.MetadataReferences, Is.Empty);
        Assert.That(new ProjectData() { ProjectReferences = default }.ProjectReferences, Is.Empty);
        Assert.That(new MetadataReferenceData() { Aliases = default }.Aliases, Is.Empty);
        Assert.That(new ProjectReferenceData() { Aliases = default }.Aliases, Is.Empty);
        Assert.That(new ParseOptionsData() { PreprocessorSymbols = default }.PreprocessorSymbols, Is.Empty);
        Assert.That(new VerificationResult() { Diagnostics = default }.Diagnostics, Is.Empty);
        Assert.That(new VerificationResult() { UnverifiedSymbols = default }.UnverifiedSymbols, Is.Empty);
        Assert.That(new VerificationResult() { TrustedAssemblies = default }.TrustedAssemblies, Is.Empty);
        Assert.That(new VerificationDiagnostic() { RelatedLocations = default }.RelatedLocations, Is.Empty);
    }

    [Test]
    public void TestNullProperties()
    {
        string NullString = Sample.CreateNull<string>();
        byte[] NullBytes = Sample.CreateNull<byte[]>();
        SourceSpan NullSpan = Sample.CreateNull<SourceSpan>();
        Version NullVersion = Sample.CreateNull<Version>();

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(() => new CodeBase() { TriggerFilePath = NullString }, Throws.ArgumentNullException);
        Assert.That(() => new ProjectData() { ProjectFilePath = NullString }, Throws.ArgumentNullException);
        Assert.That(() => new ProjectData() { AssemblyName = NullString }, Throws.ArgumentNullException);
        Assert.That(() => new ProjectData() { ParseOptions = Sample.CreateNull<ParseOptionsData>() }, Throws.ArgumentNullException);
        Assert.That(() => new ProjectData() { CompilationOptions = Sample.CreateNull<CompilationOptionsData>() }, Throws.ArgumentNullException);
        Assert.That(() => new SourceFile() { FilePath = NullString }, Throws.ArgumentNullException);
        Assert.That(() => new SourceFile() { Checksum = NullBytes }, Throws.ArgumentNullException);
        Assert.That(() => new MetadataReferenceData() { FilePath = NullString }, Throws.ArgumentNullException);
        Assert.That(() => new ParseOptionsData() { Features = Sample.CreateNull<ImmutableDictionary<string, string>>() }, Throws.ArgumentNullException);
        Assert.That(() => new CompilationOptionsData() { SpecificDiagnosticOptions = Sample.CreateNull<ImmutableDictionary<string, ReportDiagnostic>>() }, Throws.ArgumentNullException);
        Assert.That(() => new VerificationResult() { Message = NullString }, Throws.ArgumentNullException);
        Assert.That(() => new VerificationDiagnostic() { Id = NullString }, Throws.ArgumentNullException);
        Assert.That(() => new VerificationDiagnostic() { Message = NullString }, Throws.ArgumentNullException);
        Assert.That(() => new VerificationDiagnostic() { Location = NullSpan }, Throws.ArgumentNullException);
        Assert.That(() => new RelatedLocation() { Message = NullString }, Throws.ArgumentNullException);
        Assert.That(() => new RelatedLocation() { Location = NullSpan }, Throws.ArgumentNullException);
        Assert.That(() => new SourceSpan() { FilePath = NullString }, Throws.ArgumentNullException);
        Assert.That(() => new UnverifiedSymbolData() { Name = NullString }, Throws.ArgumentNullException);
        Assert.That(() => new UnverifiedSymbolData() { Description = NullString }, Throws.ArgumentNullException);
        Assert.That(() => new UnverifiedSymbolData() { Location = NullSpan }, Throws.ArgumentNullException);
        Assert.That(() => new TrustedAssemblyData() { Name = NullString }, Throws.ArgumentNullException);
        Assert.That(() => new TrustedAssemblyData() { Version = NullVersion }, Throws.ArgumentNullException);
        Assert.That(() => new TrustedAssemblyData() { ContractVersion = NullVersion }, Throws.ArgumentNullException);
        Assert.That(() => new BufferBlock() { Data = NullBytes }, Throws.ArgumentNullException);
    }

    [Test]
    public void TestDefaultValues()
    {
        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(VerificationResult.Empty.Status, Is.EqualTo(VerificationStatus.Failed));
        Assert.That(VerificationResult.Empty.CompilationId, Is.Zero);
        Assert.That(SourceFile.Empty.Text, Is.Null);
        Assert.That(TrustedAssemblyData.Empty.Version, Is.EqualTo(new Version(0, 0)));
        Assert.That(ProjectData.Empty.ParseOptions, Is.SameAs(ParseOptionsData.Empty));
        Assert.That(VerificationDiagnostic.Empty.Location, Is.SameAs(SourceSpan.Empty));
    }

    [Test]
    public void TestDefaultStrings()
    {
        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(new CodeBase().TriggerFilePath, Is.Empty);
        Assert.That(new ProjectData().ProjectFilePath, Is.Empty);
        Assert.That(new ProjectData().AssemblyName, Is.Empty);
        Assert.That(new SourceFile().FilePath, Is.Empty);
        Assert.That(new MetadataReferenceData().FilePath, Is.Empty);
        Assert.That(new VerificationResult().Message, Is.Empty);
        Assert.That(new VerificationDiagnostic().Id, Is.Empty);
        Assert.That(new VerificationDiagnostic().Message, Is.Empty);
        Assert.That(new RelatedLocation().Message, Is.Empty);
        Assert.That(new SourceSpan().FilePath, Is.Empty);
        Assert.That(new UnverifiedSymbolData().Name, Is.Empty);
        Assert.That(new UnverifiedSymbolData().Description, Is.Empty);
        Assert.That(new TrustedAssemblyData().Name, Is.Empty);
    }

    [Test]
    public void TestComputeChecksum()
    {
        const string Text = "é";

        byte[] Checksum = SourceFile.ComputeChecksum(Text);

        // The UTF-8 encoding of the text, without a byte order mark.
        byte[] Expected = SHA256.HashData([0xC3, 0xA9]);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Checksum, Is.EqualTo(Expected));
        Assert.That(() => SourceFile.ComputeChecksum(Sample.CreateNull<string>()), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("text"));
    }

    private static void AssertValueEquality<T>(Func<T> create, params ReadOnlySpan<T> differentList)
        where T : class, IEquatable<T>
    {
        T First = create();
        T Second = create();
        bool IsEqualToNull = First.Equals(Sample.CreateNull<T>());

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(First, Is.EqualTo(Second));
        Assert.That(First.GetHashCode(), Is.EqualTo(Second.GetHashCode()));
        Assert.That(IsEqualToNull, Is.False);

        foreach (T Different in differentList)
            Assert.That(Different, Is.Not.EqualTo(First));
    }

    private static SourceFile CreateSourceFile()
        => new() { FilePath = Sample.SourceFilePath, Text = Sample.SourceText, Checksum = SourceFile.ComputeChecksum(Sample.SourceText) };

    private static ProjectReferenceData CreateProjectReference()
        => new() { ProjectIndex = 1, Aliases = [Sample.Alias] };

    private static BufferBlock CreateBufferBlock()
        => BufferBlock.Default with { CompilationId = Sample.CompilationId, Data = [1, 2, 3] };
}
