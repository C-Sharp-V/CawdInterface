namespace CSharpV.Cawd.Interface.Test;

using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

internal static class Sample
{
    public const string TriggerFilePath = @"C:\Project\obj\Trigger.txt";
    public const string SymbolId = "T:My.Namespace.Foo";
    public const string ProjectFilePath = @"C:\Project\Project.csproj";
    public const string AssemblyName = "Project";
    public const string SourceFilePath = @"C:\Project\Foo.cs";
    public const string SourceText = "namespace My.Namespace; internal class Foo { }";
    public const string GeneratedFilePath = @"Generator\Generator.Foo\Foo.g.cs";
    public const string ReferencePath = @"C:\Packages\Library.dll";
    public const string Alias = "Library";
    public const string Symbol = "DEBUG";
    public const string FeatureKey = "Feature";
    public const string OtherFeatureKey = "OtherFeature";
    public const string FeatureValue = "Enabled";
    public const string DiagnosticId = "CAWD9001";
    public const string Message = "The postcondition could not be proved.";
    public const string RelatedMessage = "This is the postcondition.";
    public const string SymbolName = "Foo.Bar";
    public const string Description = "Not supported yet.";
    public const string TrustedAssemblyName = "System.Runtime";
    public const long CompilationId = 0x0123456789ABCDEF;

    public static T CreateNull<T>()
        where T : class
        => null!;

    public static SourceSpan CreateSourceSpan()
        => new()
        {
            FilePath = SourceFilePath,
            Span = new TextSpan(10, 5),
            LineSpan = new LinePositionSpan(new LinePosition(1, 2), new LinePosition(1, 7)),
        };

    public static ProjectData CreateProject(ImmutableArray<ProjectReferenceData> projectReferences)
        => new()
        {
            ProjectFilePath = ProjectFilePath,
            AssemblyName = AssemblyName,
            SourceFiles =
            [
                new SourceFile() { FilePath = SourceFilePath, Checksum = SourceFile.ComputeChecksum(SourceText) },
                new SourceFile() { FilePath = GeneratedFilePath, Text = SourceText, Checksum = SourceFile.ComputeChecksum(SourceText) },
            ],
            MetadataReferences = [new MetadataReferenceData() { FilePath = ReferencePath, Aliases = [Alias], EmbedInteropTypes = true }],
            ProjectReferences = projectReferences,
            ParseOptions = new ParseOptionsData()
            {
                LanguageVersion = LanguageVersion.CSharp14,
                PreprocessorSymbols = [Symbol],
                DocumentationMode = DocumentationMode.Diagnose,
                Features = ImmutableDictionary<string, string>.Empty.Add(FeatureKey, FeatureValue).Add(OtherFeatureKey, FeatureValue),
            },
            CompilationOptions = new CompilationOptionsData()
            {
                OutputKind = OutputKind.DynamicallyLinkedLibrary,
                NullableContextOptions = NullableContextOptions.Enable,
                AllowUnsafe = true,
                CheckOverflow = true,
                Platform = Platform.X64,
                GeneralDiagnosticOption = ReportDiagnostic.Error,
                SpecificDiagnosticOptions = ImmutableDictionary<string, ReportDiagnostic>.Empty.Add(DiagnosticId, ReportDiagnostic.Suppress),
            },
        };

    public static CodeBase CreateCodeBase()
        => new()
        {
            TriggerFilePath = TriggerFilePath,
            Projects =
            [
                CreateProject([]),
                CreateProject([new ProjectReferenceData() { ProjectIndex = 0, Aliases = [Alias] }]),
            ],
            SymbolIds = [SymbolId],
        };

    public static VerificationDiagnostic CreateDiagnostic()
        => new()
        {
            Id = DiagnosticId,
            Severity = DiagnosticSeverity.Error,
            Message = Message,
            Location = CreateSourceSpan(),
            RelatedLocations = [new RelatedLocation() { Message = RelatedMessage, Location = CreateSourceSpan() }],
        };

    public static UnverifiedSymbolData CreateUnverifiedSymbol()
        => new() { Name = SymbolName, Description = Description, Location = CreateSourceSpan() };

    public static TrustedAssemblyData CreateTrustedAssembly()
        => new() { Name = TrustedAssemblyName, Version = new Version(10, 0, 0, 0), ContractVersion = new Version(1, 2) };

    public static VerificationResult CreateVerificationResult()
        => new()
        {
            CompilationId = CompilationId,
            Status = VerificationStatus.VerificationErrors,
            Message = Message,
            Diagnostics = [CreateDiagnostic()],
            UnverifiedSymbols = [CreateUnverifiedSymbol()],
            TrustedAssemblies = [CreateTrustedAssembly()],
            IsTruncated = true,
        };

    public static byte[] Concat(byte[] first, byte[] second)
        => [.. first, .. second];
}
