namespace CSharpV.Cawd.Interface;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis.Text;

/// <summary>
/// Serializes and deserializes the data exchanged between the clients and the CAWD compiler.
/// </summary>
public static partial class Serializer
{
    private const int KeyTag = 1;
    private const int ValueTag = 2;
    private const int UndefinedVersionPart = -1;

    // The delegates of methods passed at several places are created once. The compiler would otherwise share one lazily created delegate between these places.
    private static readonly Action<ByteWriter, SourceSpan> SourceSpanWriter = WriteSourceSpan;
    private static readonly Action<ByteWriter, LinePosition> LinePositionWriter = WriteLinePosition;
    private static readonly Action<ByteWriter, Version> VersionWriter = WriteVersion;

    private static void WriteSourceSpan(ByteWriter writer, SourceSpan sourceSpan)
    {
        writer.WriteStringField(1, sourceSpan.FilePath);
        writer.WriteObjectField(2, sourceSpan.Span, WriteTextSpan);
        writer.WriteObjectField(3, sourceSpan.LineSpan, WriteLinePositionSpan);
    }

    private static SourceSpan ReadSourceSpan(ByteReader reader)
        => reader.ReadObject(SourceSpan.Empty, (sourceSpan, tag, field) => tag switch
        {
            1 => sourceSpan with { FilePath = field.ReadString() },
            2 => sourceSpan with { Span = ReadTextSpan(field) },
            3 => sourceSpan with { LineSpan = ReadLinePositionSpan(field) },
            _ => sourceSpan,
        });

    private static void WriteLinePositionSpan(ByteWriter writer, LinePositionSpan lineSpan)
    {
        writer.WriteObjectField(1, lineSpan.Start, LinePositionWriter);
        writer.WriteObjectField(2, lineSpan.End, LinePositionWriter);
    }

    private static LinePositionSpan ReadLinePositionSpan(ByteReader reader)
    {
        // Both positions are read before the span is created, since the span checks that the end doesn't precede the start.
        (LinePosition Start, LinePosition End) = reader.ReadObject((default(LinePosition), default(LinePosition)), (positions, tag, field) => tag switch
        {
            1 => positions with { Item1 = ReadLinePosition(field) },
            2 => positions with { Item2 = ReadLinePosition(field) },
            _ => positions,
        });

        return new LinePositionSpan(Start, End);
    }

    private static void WriteTextSpan(ByteWriter writer, TextSpan span)
    {
        writer.WriteInt32Field(1, span.Start);
        writer.WriteInt32Field(2, span.Length);
    }

    private static TextSpan ReadTextSpan(ByteReader reader)
        => reader.ReadObject(default(TextSpan), (span, tag, field) => tag switch
        {
            1 => new TextSpan(field.ReadInt32(), span.Length),
            2 => new TextSpan(span.Start, field.ReadInt32()),
            _ => span,
        });

    private static void WriteLinePosition(ByteWriter writer, LinePosition position)
    {
        writer.WriteInt32Field(1, position.Line);
        writer.WriteInt32Field(2, position.Character);
    }

    private static LinePosition ReadLinePosition(ByteReader reader)
        => reader.ReadObject(default(LinePosition), (position, tag, field) => tag switch
        {
            1 => new LinePosition(field.ReadInt32(), position.Character),
            2 => new LinePosition(position.Line, field.ReadInt32()),
            _ => position,
        });

    private static void WriteVersion(ByteWriter writer, Version version)
    {
        writer.WriteInt32Field(1, version.Major);
        writer.WriteInt32Field(2, version.Minor);

        // A missing build or revision field means an undefined part.
        if (version.Build >= 0)
            writer.WriteInt32Field(3, version.Build);

        if (version.Revision >= 0)
            writer.WriteInt32Field(4, version.Revision);
    }

    private static Version ReadVersion(ByteReader reader)
    {
        (int Major, int Minor, int Build, int Revision) = reader.ReadObject((0, 0, UndefinedVersionPart, UndefinedVersionPart), (parts, tag, field) => tag switch
        {
            1 => parts with { Item1 = field.ReadInt32() },
            2 => parts with { Item2 = field.ReadInt32() },
            3 => parts with { Item3 = field.ReadInt32() },
            4 => parts with { Item4 = field.ReadInt32() },
            _ => parts,
        });

        return Build == UndefinedVersionPart
            ? new Version(Major, Minor)
            : Revision == UndefinedVersionPart
                ? new Version(Major, Minor, Build)
                : new Version(Major, Minor, Build, Revision);
    }

    private static void WriteDictionaryField<TValue>(ByteWriter writer, int tag, ImmutableDictionary<string, TValue> dictionary, Action<ByteWriter, TValue> writeValueField)
    {
        // The entries are sorted so that the same dictionary always gives the same data.
        ImmutableArray<KeyValuePair<string, TValue>> EntryList = [.. dictionary.OrderBy(entry => entry.Key, StringComparer.Ordinal)];

        writer.WriteArrayField(tag, EntryList, (entryWriter, entry) =>
        {
            entryWriter.WriteStringField(KeyTag, entry.Key);
            writeValueField(entryWriter, entry.Value);
        });
    }

    private static ImmutableDictionary<string, TValue> ReadDictionary<TValue>(ByteReader reader, TValue defaultValue, Func<ByteReader, TValue> readValue)
    {
        ImmutableArray<KeyValuePair<string, TValue>> EntryList = reader.ReadArray(entryReader => entryReader.ReadObject(
            new KeyValuePair<string, TValue>(string.Empty, defaultValue),
            (entry, tag, field) => tag switch
            {
                KeyTag => new KeyValuePair<string, TValue>(field.ReadString(), entry.Value),
                ValueTag => new KeyValuePair<string, TValue>(entry.Key, readValue(field)),
                _ => entry,
            }));

        return ImmutableDictionary.CreateRange(EntryList);
    }
}
