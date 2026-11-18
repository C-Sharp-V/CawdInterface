namespace CSharpV.Cawd.Interface;

using Microsoft.CodeAnalysis;

/// <summary>
/// Serializes and deserializes the data exchanged between the clients and the CAWD compiler.
/// </summary>
public static partial class Serializer
{
    private static void WriteVerificationResult(ByteWriter writer, VerificationResult verificationResult)
    {
        writer.WriteInt64Field(1, verificationResult.CompilationId);
        writer.WriteInt32Field(2, (int)verificationResult.Status);
        writer.WriteStringField(3, verificationResult.Message);
        writer.WriteArrayField(4, verificationResult.Diagnostics, WriteDiagnostic);
        writer.WriteArrayField(5, verificationResult.UnverifiedSymbols, WriteUnverifiedSymbol);
        writer.WriteArrayField(6, verificationResult.TrustedAssemblies, WriteTrustedAssembly);
        writer.WriteBooleanField(7, verificationResult.IsTruncated);
    }

    private static VerificationResult ReadVerificationResult(ByteReader reader)
        => reader.ReadObject(VerificationResult.Empty, (verificationResult, tag, field) => tag switch
        {
            1 => verificationResult with { CompilationId = field.ReadInt64() },
            2 => verificationResult with { Status = (VerificationStatus)field.ReadInt32() },
            3 => verificationResult with { Message = field.ReadString() },
            4 => verificationResult with { Diagnostics = field.ReadArray(ReadDiagnostic) },
            5 => verificationResult with { UnverifiedSymbols = field.ReadArray(ReadUnverifiedSymbol) },
            6 => verificationResult with { TrustedAssemblies = field.ReadArray(ReadTrustedAssembly) },
            7 => verificationResult with { IsTruncated = field.ReadBoolean() },
            _ => verificationResult,
        });

    private static void WriteDiagnostic(ByteWriter writer, VerificationDiagnostic diagnostic)
    {
        writer.WriteStringField(1, diagnostic.Id);
        writer.WriteInt32Field(2, (int)diagnostic.Severity);
        writer.WriteStringField(3, diagnostic.Message);
        writer.WriteObjectField(4, diagnostic.Location, SourceSpanWriter);
        writer.WriteArrayField(5, diagnostic.RelatedLocations, WriteRelatedLocation);
    }

    private static VerificationDiagnostic ReadDiagnostic(ByteReader reader)
        => reader.ReadObject(VerificationDiagnostic.Empty, (diagnostic, tag, field) => tag switch
        {
            1 => diagnostic with { Id = field.ReadString() },
            2 => diagnostic with { Severity = (DiagnosticSeverity)field.ReadInt32() },
            3 => diagnostic with { Message = field.ReadString() },
            4 => diagnostic with { Location = ReadSourceSpan(field) },
            5 => diagnostic with { RelatedLocations = field.ReadArray(ReadRelatedLocation) },
            _ => diagnostic,
        });

    private static void WriteRelatedLocation(ByteWriter writer, RelatedLocation relatedLocation)
    {
        writer.WriteStringField(1, relatedLocation.Message);
        writer.WriteObjectField(2, relatedLocation.Location, SourceSpanWriter);
    }

    private static RelatedLocation ReadRelatedLocation(ByteReader reader)
        => reader.ReadObject(RelatedLocation.Empty, (relatedLocation, tag, field) => tag switch
        {
            1 => relatedLocation with { Message = field.ReadString() },
            2 => relatedLocation with { Location = ReadSourceSpan(field) },
            _ => relatedLocation,
        });

    private static void WriteUnverifiedSymbol(ByteWriter writer, UnverifiedSymbolData symbol)
    {
        writer.WriteStringField(1, symbol.Name);
        writer.WriteStringField(2, symbol.Description);
        writer.WriteObjectField(3, symbol.Location, SourceSpanWriter);
    }

    private static UnverifiedSymbolData ReadUnverifiedSymbol(ByteReader reader)
        => reader.ReadObject(UnverifiedSymbolData.Empty, (symbol, tag, field) => tag switch
        {
            1 => symbol with { Name = field.ReadString() },
            2 => symbol with { Description = field.ReadString() },
            3 => symbol with { Location = ReadSourceSpan(field) },
            _ => symbol,
        });

    private static void WriteTrustedAssembly(ByteWriter writer, TrustedAssemblyData assembly)
    {
        writer.WriteStringField(1, assembly.Name);
        writer.WriteObjectField(2, assembly.Version, VersionWriter);
        writer.WriteObjectField(3, assembly.ContractVersion, VersionWriter);
    }

    private static TrustedAssemblyData ReadTrustedAssembly(ByteReader reader)
        => reader.ReadObject(TrustedAssemblyData.Empty, (assembly, tag, field) => tag switch
        {
            1 => assembly with { Name = field.ReadString() },
            2 => assembly with { Version = ReadVersion(field) },
            3 => assembly with { ContractVersion = ReadVersion(field) },
            _ => assembly,
        });
}
