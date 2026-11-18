namespace CSharpV.Cawd.Interface.Test;

using System;
using System.Collections.Immutable;
using System.IO;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;

[TestFixture]
internal class SerializerTest
{
    [Test]
    public void TestCodeBaseRoundTrip()
    {
        CodeBase CodeBase = Sample.CreateCodeBase();

        byte[] Data = Serializer.SerializeCodeBase(CodeBase);
        CodeBase Deserialized = Serializer.DeserializeCodeBase(Data);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Deserialized, Is.EqualTo(CodeBase));
        Assert.That(Deserialized.Projects[0].SourceFiles[0].Text, Is.Null);
        Assert.That(Deserialized.Projects[0].SourceFiles[1].Text, Is.EqualTo(Sample.SourceText));
    }

    [Test]
    public void TestCodeBaseSameData()
    {
        byte[] First = Serializer.SerializeCodeBase(Sample.CreateCodeBase());
        byte[] Second = Serializer.SerializeCodeBase(Sample.CreateCodeBase());

        Assert.That(First, Is.EqualTo(Second));
    }

    [Test]
    public void TestDictionaryEntryOrder()
    {
        const string First = "Alpha";
        const string Second = "Beta";

        ParseOptionsData Options = ParseOptionsData.Empty with { Features = ImmutableDictionary<string, string>.Empty.Add(Second, Sample.FeatureValue).Add(First, Sample.FeatureValue) };
        CodeBase CodeBase = CodeBase.Empty with { Projects = [ProjectData.Empty with { ParseOptions = Options }] };

        byte[] Data = Serializer.SerializeCodeBase(CodeBase);
        int FirstIndex = Data.AsSpan().IndexOf(Encoding.UTF8.GetBytes(First));
        int SecondIndex = Data.AsSpan().IndexOf(Encoding.UTF8.GetBytes(Second));

        // The entries are written in the ordinal order of their keys.
        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(FirstIndex, Is.Positive);
        Assert.That(FirstIndex, Is.LessThan(SecondIndex));
    }

    [Test]
    public void TestDeserializeEntryWithoutValue()
    {
        const string Key = "Key";

        // A feature with a key but no value.
        ByteWriter Writer = new();
        Writer.WriteArrayField(2, [Key], (projectWriter, key) => projectWriter.WriteObjectField(6, key, (optionsWriter, item) => optionsWriter.WriteArrayField(4, [item], (entryWriter, entry) => entryWriter.WriteStringField(1, entry))));

        CodeBase Deserialized = Serializer.DeserializeCodeBase(Writer.ToArray());

        Assert.That(Deserialized.Projects[0].ParseOptions.Features, Does.ContainKey(Key).WithValue(string.Empty));
    }

    [Test]
    public void TestDeserializeEntryWithoutKey()
    {
        const string Value = "Value";

        // A feature with a value but no key.
        ByteWriter Writer = new();
        Writer.WriteArrayField(2, [Value], (projectWriter, value) => projectWriter.WriteObjectField(6, value, (optionsWriter, item) => optionsWriter.WriteArrayField(4, [item], (entryWriter, entry) => entryWriter.WriteStringField(2, entry))));

        CodeBase Deserialized = Serializer.DeserializeCodeBase(Writer.ToArray());

        Assert.That(Deserialized.Projects[0].ParseOptions.Features, Does.ContainKey(string.Empty).WithValue(Value));
    }

    [Test]
    public void TestCodeBaseUndefinedEnumValues()
    {
        const LanguageVersion UndefinedLanguageVersion = (LanguageVersion)12345;
        const ReportDiagnostic UndefinedReportDiagnostic = (ReportDiagnostic)42;

        ProjectData Project = ProjectData.Empty with
        {
            ParseOptions = ParseOptionsData.Empty with { LanguageVersion = UndefinedLanguageVersion },
            CompilationOptions = CompilationOptionsData.Empty with { GeneralDiagnosticOption = UndefinedReportDiagnostic },
        };
        CodeBase CodeBase = CodeBase.Empty with { Projects = [Project] };

        CodeBase Deserialized = Serializer.DeserializeCodeBase(Serializer.SerializeCodeBase(CodeBase));

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Deserialized.Projects[0].ParseOptions.LanguageVersion, Is.EqualTo(UndefinedLanguageVersion));
        Assert.That(Deserialized.Projects[0].CompilationOptions.GeneralDiagnosticOption, Is.EqualTo(UndefinedReportDiagnostic));
    }

    [Test]
    public void TestSerializeNullCodeBase()
    {
        CodeBase NullCodeBase = Sample.CreateNull<CodeBase>();

        Assert.That(() => Serializer.SerializeCodeBase(NullCodeBase), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("codeBase"));
    }

    [Test]
    public void TestSerializeCodeBaseWithoutProject()
        => Assert.That(() => Serializer.SerializeCodeBase(CodeBase.Empty), Throws.ArgumentException.With.Message.StartsWith("The code base contains no project."));

    [TestCase(1, "Project 1 references project 2, which is not in the code base.", 2)]
    [TestCase(1, "Project 1 references project -1, which is not in the code base.", -1)]
    [TestCase(1, "Project 1 references itself.", 1)]
    [TestCase(1, "The project references contain a cycle.", 0)]
    public void TestSerializeInvalidCodeBase(int firstReference, string expected, int secondReference)
    {
        CodeBase CodeBase = CreateCodeBase(firstReference, secondReference);

        Assert.That(() => Serializer.SerializeCodeBase(CodeBase), Throws.ArgumentException.With.Message.StartsWith(expected));
    }

    [Test]
    public void TestSerializeCodeBaseLongerCycle()
    {
        CodeBase CodeBase = CodeBase.Empty with
        {
            Projects =
            [
                CreateProject(1),
                CreateProject(2),
                CreateProject(0),
            ],
        };

        Assert.That(() => Serializer.SerializeCodeBase(CodeBase), Throws.ArgumentException.With.Message.StartsWith("The project references contain a cycle."));
    }

    [Test]
    public void TestSerializeCodeBaseForwardReferences()
    {
        // Projects that reference projects with a higher index, with no cycle. Project 2 is reached twice from project 0, directly and through project 1.
        CodeBase CodeBase = CodeBase.Empty with
        {
            Projects =
            [
                ProjectData.Empty with { ProjectReferences = [new ProjectReferenceData() { ProjectIndex = 1 }, new ProjectReferenceData() { ProjectIndex = 2 }] },
                CreateProject(2),
                ProjectData.Empty,
            ],
        };

        CodeBase Deserialized = Serializer.DeserializeCodeBase(Serializer.SerializeCodeBase(CodeBase));

        Assert.That(Deserialized, Is.EqualTo(CodeBase));
    }

    [Test]
    public void TestSerializeCodeBaseSharedReference()
    {
        CodeBase CodeBase = CodeBase.Empty with
        {
            Projects =
            [
                ProjectData.Empty,
                CreateProject(0),
                CreateProject(0) with { ProjectReferences = [new ProjectReferenceData() { ProjectIndex = 0 }, new ProjectReferenceData() { ProjectIndex = 1 }] },
            ],
        };

        CodeBase Deserialized = Serializer.DeserializeCodeBase(Serializer.SerializeCodeBase(CodeBase));

        Assert.That(Deserialized, Is.EqualTo(CodeBase));
    }

    [Test]
    public void TestDeserializeNullData()
    {
        byte[] NullData = Sample.CreateNull<byte[]>();

        Assert.That(() => Serializer.DeserializeCodeBase(NullData), Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("data"));
    }

    [Test]
    public void TestDeserializeCodeBaseWithoutProject()
        => Assert.That(() => Serializer.DeserializeCodeBase([]), Throws.TypeOf<InvalidDataException>().With.Message.EqualTo("The code base contains no project."));

    [Test]
    public void TestDeserializeInvalidCodeBase()
    {
        // A code base with a single project that references itself.
        ByteWriter Writer = new();
        Writer.WriteArrayField(2, [0], (projectWriter, index) => projectWriter.WriteArrayField(5, [index], (referenceWriter, item) => referenceWriter.WriteInt32Field(1, item)));

        Assert.That(() => Serializer.DeserializeCodeBase(Writer.ToArray()), Throws.TypeOf<InvalidDataException>().With.Message.EqualTo("Project 0 references itself."));
    }

    [Test]
    public void TestDeserializeTruncatedBlock()
    {
        byte[] Data = Serializer.SerializeCodeBase(Sample.CreateCodeBase());
        byte[] Truncated = Data[..^1];

        Assert.That(() => Serializer.DeserializeCodeBase(Truncated), Throws.TypeOf<InvalidDataException>().With.Message.EqualTo("The length of a block is invalid."));
    }

    [Test]
    public void TestDeserializeNegativeBlockLength()
    {
        // A compilation ID field with a length of -1.
        byte[] Data = [1, 0, 0, 0, 0xFF, 0xFF, 0xFF, 0xFF];

        Assert.That(() => Serializer.DeserializeVerificationResult(Data), Throws.TypeOf<InvalidDataException>().With.Message.EqualTo("The length of a block is invalid."));
    }

    [Test]
    public void TestDeserializeTruncatedTag()
    {
        byte[] Data = Sample.Concat(Serializer.SerializeVerificationResult(Sample.CreateVerificationResult()), [1, 0]);

        Assert.That(() => Serializer.DeserializeVerificationResult(Data), Throws.TypeOf<InvalidDataException>().With.Message.EqualTo("The data is truncated."));
    }

    [Test]
    public void TestDeserializeTruncatedValue()
    {
        // A compilation ID field that contains only 2 bytes.
        ByteWriter Writer = new();
        Writer.WriteBytesField(1, [1, 2]);

        Assert.That(() => Serializer.DeserializeVerificationResult(Writer.ToArray()), Throws.TypeOf<InvalidDataException>().With.Message.EqualTo("The data is truncated."));
    }

    [Test]
    public void TestDeserializeInvalidValue()
    {
        // A diagnostic whose span starts at -1.
        ByteWriter Writer = new();
        Writer.WriteArrayField(4, [-1], (diagnosticWriter, start) => diagnosticWriter.WriteObjectField(4, start, (locationWriter, value) => locationWriter.WriteObjectField(2, value, (spanWriter, item) => spanWriter.WriteInt32Field(1, item))));

        Assert.That(() => Serializer.DeserializeVerificationResult(Writer.ToArray()), Throws.TypeOf<InvalidDataException>().With.Message.StartsWith("The data contains an invalid value: "));
    }

    [Test]
    public void TestDeserializeUnknownFields()
    {
        ByteWriter Writer = new();
        Writer.WriteInt32Field(99, 5);
        byte[] UnknownField = Writer.ToArray();
        CodeBase CodeBase = Sample.CreateCodeBase();
        VerificationResult VerificationResult = Sample.CreateVerificationResult();

        CodeBase DeserializedCodeBase = Serializer.DeserializeCodeBase(Sample.Concat(Serializer.SerializeCodeBase(CodeBase), UnknownField));
        VerificationResult DeserializedResult = Serializer.DeserializeVerificationResult(Sample.Concat(UnknownField, Serializer.SerializeVerificationResult(VerificationResult)));

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(DeserializedCodeBase, Is.EqualTo(CodeBase));
        Assert.That(DeserializedResult, Is.EqualTo(VerificationResult));
    }

    [Test]
    public void TestDeserializeUnknownNestedFields()
    {
        // Unknown fields in each nested object of a verification result.
        ByteWriter Writer = new();
        Writer.WriteArrayField(4, [0], (diagnosticWriter, item) =>
        {
            diagnosticWriter.WriteInt32Field(99, item);
            diagnosticWriter.WriteObjectField(4, item, WriteUnknownSpanFields);
            diagnosticWriter.WriteArrayField(5, [item], (relatedWriter, value) => relatedWriter.WriteInt32Field(99, value));
        });
        Writer.WriteArrayField(5, [0], (symbolWriter, item) => symbolWriter.WriteInt32Field(99, item));
        Writer.WriteArrayField(6, [0], (assemblyWriter, item) =>
        {
            assemblyWriter.WriteInt32Field(99, item);
            assemblyWriter.WriteObjectField(2, item, (versionWriter, value) => versionWriter.WriteInt32Field(99, value));
        });

        VerificationResult Deserialized = Serializer.DeserializeVerificationResult(Writer.ToArray());
        VerificationResult Expected = VerificationResult.Empty with
        {
            Diagnostics = [VerificationDiagnostic.Empty with { RelatedLocations = [RelatedLocation.Empty] }],
            UnverifiedSymbols = [UnverifiedSymbolData.Empty],
            TrustedAssemblies = [TrustedAssemblyData.Empty],
        };

        Assert.That(Deserialized, Is.EqualTo(Expected));
    }

    [Test]
    public void TestDeserializeUnknownCodeBaseFields()
    {
        // Unknown fields in each nested object of a code base.
        ByteWriter Writer = new();
        Writer.WriteArrayField(2, [0], (projectWriter, item) =>
        {
            projectWriter.WriteInt32Field(99, item);
            projectWriter.WriteArrayField(3, [item], (fileWriter, value) => fileWriter.WriteInt32Field(99, value));
            projectWriter.WriteArrayField(4, [item], (referenceWriter, value) => referenceWriter.WriteInt32Field(99, value));
            projectWriter.WriteArrayField(5, [1], (referenceWriter, value) => referenceWriter.WriteInt32Field(99, value));
            projectWriter.WriteObjectField(6, item, (optionsWriter, value) =>
            {
                optionsWriter.WriteInt32Field(99, value);
                optionsWriter.WriteArrayField(4, [value], (entryWriter, entry) => entryWriter.WriteInt32Field(99, entry));
            });
            projectWriter.WriteObjectField(7, item, (optionsWriter, value) => optionsWriter.WriteInt32Field(99, value));
        });
        Writer.WriteArrayField(2, [0], (projectWriter, item) => projectWriter.WriteInt32Field(99, item));

        CodeBase Deserialized = Serializer.DeserializeCodeBase(Writer.ToArray());

        // The second Projects field replaces the first one.
        Assert.That(Deserialized, Is.EqualTo(CodeBase.Empty with { Projects = [ProjectData.Empty] }));
    }

    [Test]
    public void TestDeserializeMissingFields()
        => Assert.That(Serializer.DeserializeVerificationResult([]), Is.EqualTo(VerificationResult.Empty));

    [Test]
    public void TestVerificationResultRoundTrip()
    {
        VerificationResult VerificationResult = Sample.CreateVerificationResult();

        VerificationResult Deserialized = Serializer.DeserializeVerificationResult(Serializer.SerializeVerificationResult(VerificationResult));

        Assert.That(Deserialized, Is.EqualTo(VerificationResult));
    }

    [Test]
    public void TestVerificationResultUndefinedEnumValues()
    {
        const VerificationStatus UndefinedStatus = (VerificationStatus)42;
        const DiagnosticSeverity UndefinedSeverity = (DiagnosticSeverity)42;

        VerificationResult VerificationResult = VerificationResult.Empty with
        {
            Status = UndefinedStatus,
            Diagnostics = [VerificationDiagnostic.Empty with { Severity = UndefinedSeverity }],
        };

        VerificationResult Deserialized = Serializer.DeserializeVerificationResult(Serializer.SerializeVerificationResult(VerificationResult));

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(Deserialized.Status, Is.EqualTo(UndefinedStatus));
        Assert.That(Deserialized.Diagnostics[0].Severity, Is.EqualTo(UndefinedSeverity));
    }

    [TestCase("1.2")]
    [TestCase("1.2.3")]
    [TestCase("1.2.3.4")]
    public void TestVersionRoundTrip(string version)
    {
        VerificationResult VerificationResult = VerificationResult.Empty with
        {
            TrustedAssemblies = [TrustedAssemblyData.Empty with { Version = Version.Parse(version) }],
        };

        VerificationResult Deserialized = Serializer.DeserializeVerificationResult(Serializer.SerializeVerificationResult(VerificationResult));

        Assert.That(Deserialized.TrustedAssemblies[0].Version.ToString(), Is.EqualTo(version));
    }

    private static void WriteUnknownSpanFields(ByteWriter writer, int value)
    {
        writer.WriteInt32Field(99, value);
        writer.WriteObjectField(2, value, (spanWriter, item) => spanWriter.WriteInt32Field(99, item));
        writer.WriteObjectField(3, value, (lineSpanWriter, item) =>
        {
            lineSpanWriter.WriteInt32Field(99, item);
            lineSpanWriter.WriteObjectField(1, item, (positionWriter, position) => positionWriter.WriteInt32Field(99, position));
        });
    }

    private static ProjectData CreateProject(int referencedIndex)
        => ProjectData.Empty with { ProjectReferences = [new ProjectReferenceData() { ProjectIndex = referencedIndex }] };

    private static CodeBase CreateCodeBase(int firstReference, int secondReference)
        => CodeBase.Empty with { Projects = [CreateProject(firstReference), CreateProject(secondReference)] };
}
