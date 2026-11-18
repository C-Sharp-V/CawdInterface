namespace CSharpV.Cawd.Interface;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

/// <summary>
/// Serializes and deserializes the data exchanged between the clients and the CAWD compiler.
/// </summary>
public static partial class Serializer
{
    private static void WriteCodeBase(ByteWriter writer, CodeBase codeBase)
    {
        writer.WriteStringField(1, codeBase.TriggerFilePath);
        writer.WriteArrayField(2, codeBase.Projects, WriteProject);
        writer.WriteStringArrayField(3, codeBase.SymbolIds);
    }

    private static CodeBase ReadCodeBase(ByteReader reader)
        => reader.ReadObject(CodeBase.Empty, (codeBase, tag, field) => tag switch
        {
            1 => codeBase with { TriggerFilePath = field.ReadString() },
            2 => codeBase with { Projects = field.ReadArray(ReadProject) },
            3 => codeBase with { SymbolIds = field.ReadStringArray() },
            _ => codeBase,
        });

    private static void WriteProject(ByteWriter writer, ProjectData project)
    {
        writer.WriteStringField(1, project.ProjectFilePath);
        writer.WriteStringField(2, project.AssemblyName);
        writer.WriteArrayField(3, project.SourceFiles, WriteSourceFile);
        writer.WriteArrayField(4, project.MetadataReferences, WriteMetadataReference);
        writer.WriteArrayField(5, project.ProjectReferences, WriteProjectReference);
        writer.WriteObjectField(6, project.ParseOptions, WriteParseOptions);
        writer.WriteObjectField(7, project.CompilationOptions, WriteCompilationOptions);
    }

    private static ProjectData ReadProject(ByteReader reader)
        => reader.ReadObject(ProjectData.Empty, (project, tag, field) => tag switch
        {
            1 => project with { ProjectFilePath = field.ReadString() },
            2 => project with { AssemblyName = field.ReadString() },
            3 => project with { SourceFiles = field.ReadArray(ReadSourceFile) },
            4 => project with { MetadataReferences = field.ReadArray(ReadMetadataReference) },
            5 => project with { ProjectReferences = field.ReadArray(ReadProjectReference) },
            6 => project with { ParseOptions = ReadParseOptions(field) },
            7 => project with { CompilationOptions = ReadCompilationOptions(field) },
            _ => project,
        });

    private static void WriteSourceFile(ByteWriter writer, SourceFile sourceFile)
    {
        writer.WriteStringField(1, sourceFile.FilePath);

        // A missing text field means a null text.
        if (sourceFile.Text is not null)
            writer.WriteStringField(2, sourceFile.Text);

        writer.WriteBytesField(3, sourceFile.Checksum);
    }

    private static SourceFile ReadSourceFile(ByteReader reader)
        => reader.ReadObject(SourceFile.Empty, (sourceFile, tag, field) => tag switch
        {
            1 => sourceFile with { FilePath = field.ReadString() },
            2 => sourceFile with { Text = field.ReadString() },
            3 => sourceFile with { Checksum = field.ReadBytes() },
            _ => sourceFile,
        });

    private static void WriteMetadataReference(ByteWriter writer, MetadataReferenceData reference)
    {
        writer.WriteStringField(1, reference.FilePath);
        writer.WriteStringArrayField(2, reference.Aliases);
        writer.WriteBooleanField(3, reference.EmbedInteropTypes);
    }

    private static MetadataReferenceData ReadMetadataReference(ByteReader reader)
        => reader.ReadObject(MetadataReferenceData.Empty, (reference, tag, field) => tag switch
        {
            1 => reference with { FilePath = field.ReadString() },
            2 => reference with { Aliases = field.ReadStringArray() },
            3 => reference with { EmbedInteropTypes = field.ReadBoolean() },
            _ => reference,
        });

    private static void WriteProjectReference(ByteWriter writer, ProjectReferenceData reference)
    {
        writer.WriteInt32Field(1, reference.ProjectIndex);
        writer.WriteStringArrayField(2, reference.Aliases);
    }

    private static ProjectReferenceData ReadProjectReference(ByteReader reader)
        => reader.ReadObject(ProjectReferenceData.Empty, (reference, tag, field) => tag switch
        {
            1 => reference with { ProjectIndex = field.ReadInt32() },
            2 => reference with { Aliases = field.ReadStringArray() },
            _ => reference,
        });

    private static void WriteParseOptions(ByteWriter writer, ParseOptionsData options)
    {
        writer.WriteInt32Field(1, (int)options.LanguageVersion);
        writer.WriteStringArrayField(2, options.PreprocessorSymbols);
        writer.WriteInt32Field(3, (int)options.DocumentationMode);
        WriteDictionaryField(writer, 4, options.Features, (valueWriter, value) => valueWriter.WriteStringField(ValueTag, value));
    }

    private static ParseOptionsData ReadParseOptions(ByteReader reader)
        => reader.ReadObject(ParseOptionsData.Empty, (options, tag, field) => tag switch
        {
            1 => options with { LanguageVersion = (LanguageVersion)field.ReadInt32() },
            2 => options with { PreprocessorSymbols = field.ReadStringArray() },
            3 => options with { DocumentationMode = (DocumentationMode)field.ReadInt32() },
            4 => options with { Features = ReadDictionary(field, string.Empty, valueReader => valueReader.ReadString()) },
            _ => options,
        });

    private static void WriteCompilationOptions(ByteWriter writer, CompilationOptionsData options)
    {
        writer.WriteInt32Field(1, (int)options.OutputKind);
        writer.WriteInt32Field(2, (int)options.NullableContextOptions);
        writer.WriteBooleanField(3, options.AllowUnsafe);
        writer.WriteBooleanField(4, options.CheckOverflow);
        writer.WriteInt32Field(5, (int)options.Platform);
        writer.WriteInt32Field(6, (int)options.GeneralDiagnosticOption);
        WriteDictionaryField(writer, 7, options.SpecificDiagnosticOptions, (valueWriter, value) => valueWriter.WriteInt32Field(ValueTag, (int)value));
    }

    private static CompilationOptionsData ReadCompilationOptions(ByteReader reader)
        => reader.ReadObject(CompilationOptionsData.Empty, (options, tag, field) => tag switch
        {
            1 => options with { OutputKind = (OutputKind)field.ReadInt32() },
            2 => options with { NullableContextOptions = (NullableContextOptions)field.ReadInt32() },
            3 => options with { AllowUnsafe = field.ReadBoolean() },
            4 => options with { CheckOverflow = field.ReadBoolean() },
            5 => options with { Platform = (Platform)field.ReadInt32() },
            6 => options with { GeneralDiagnosticOption = (ReportDiagnostic)field.ReadInt32() },
            7 => options with { SpecificDiagnosticOptions = ReadDictionary(field, ReportDiagnostic.Default, valueReader => (ReportDiagnostic)valueReader.ReadInt32()) },
            _ => options,
        });
}
