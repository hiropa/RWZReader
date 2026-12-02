using System.Buffers.Binary;
using System.Text;

namespace RwzReader.Core;

public sealed class RulesStream
{
    public const int HeaderLength = 0x2C;
    public const int FooterThreshold = 24;
    public const int MinimumRuleBytes = 29;

    public byte[] Header { get; private set; } = new byte[HeaderLength];

    public byte[] Trailer { get; private set; } = [];

    public List<Rule> Rules { get; } = [];

    public List<ParseWarning> Warnings { get; } = [];

    public byte[]? ClassDescriptor { get; private set; }

    public bool IsDirty { get; private set; }

    private long _originalCount;
    private bool _countExtended;

    public static RulesStream Load(string path)
    {
        var bytes = File.ReadAllBytes(path);
        return Parse(bytes);
    }

    public static RulesStream Parse(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        var stream = new RulesStream();
        var warnings = stream.Warnings;

        if (bytes.Length < HeaderLength + 2)
        {
            throw new RwzFormatException($"Datei zu kurz ({bytes.Length} Byte); mindestens {HeaderLength + 2} Byte erwartet.");
        }

        stream.Header = bytes[..HeaderLength];
        var pos = HeaderLength;

        (long count, int countBytes) = ReadCount(bytes, pos);
        stream._originalCount = count;
        stream._countExtended = countBytes > 2;
        pos += countBytes;

        if (count > 0 && bytes.Length - pos >= 4)
        {
            uint firstStamp = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(pos, 4)) & 0x00FFFFFF;
            if (firstStamp is < 960_706 or > 0x160000)
            {
                throw new RwzUnsupportedGenerationException(
                    $"Kein modernes RWZ-Format (Generation G2) erkannt: Versionsstempel 0x{firstStamp:X}. " +
                    "Exporte für Outlook 98/2000 werden nicht unterstützt.");
            }
        }

        while (pos < bytes.Length && stream.Rules.Count < count)
        {
            int ruleStart = pos;
            int remaining = bytes.Length - pos;
            if (remaining < MinimumRuleBytes)
            {
                warnings.Add(new ParseWarning(ParseWarningKind.TruncatedRule, ruleStart,
                    "Zu wenig Bytes für einen weiteren Regel-Record; Rest als Trailer bewahrt."));
                break;
            }

            uint stamp = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(pos, 4)) & 0x00FFFFFF;
            if (stamp is < 960_706 or > 0x160000)
            {
                warnings.Add(new ParseWarning(ParseWarningKind.TrailerUnexpected, ruleStart,
                    "Bytefolge vor Regelende sieht nicht wie ein Regel-Record aus; Rest als Trailer bewahrt."));
                break;
            }

            Rule? rule = null;
            byte[]? descriptor = null;
            try
            {
                rule = ParseRule(bytes, ref pos, warnings, ruleStart, out descriptor);
            }
            catch (RwzUnsupportedGenerationException)
            {
                throw;
            }
            catch (RwzFormatException)
            {
                pos = ruleStart;
                warnings.Add(new ParseWarning(ParseWarningKind.TruncatedRule, ruleStart,
                    "Unvollständiger Regel-Record am Dateiende; Rest als Trailer bewahrt."));
                break;
            }

            if (rule is not null)
            {
                rule.Index = stream.Rules.Count;
                stream.Rules.Add(rule);
            }

            stream.ClassDescriptor ??= descriptor;
        }

        stream.Trailer = bytes[pos..];

        if (stream.Rules.Count != count)
        {
            warnings.Add(new ParseWarning(ParseWarningKind.CountMismatch, HeaderLength,
                $"Anzahl im Header ({count}) stimmt nicht mit geparsten Regeln ({stream.Rules.Count}) überein."));
        }

        return stream;
    }

    private static (long count, int bytes) ReadCount(byte[] bytes, int pos)
    {
        if (pos + 2 > bytes.Length)
        {
            throw new RwzFormatException("Unerwartetes Dateiende beim Lesen der Regelanzahl.");
        }

        ushort count16 = BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(pos, 2));
        if (count16 != 0xFFFF)
        {
            return (count16, 2);
        }

        if (pos + 6 > bytes.Length)
        {
            throw new RwzFormatException("Unerwartetes Dateiende beim Lesen der erweiterten Regelanzahl.");
        }

        uint count32 = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(pos + 2, 4));
        return (count32, 6);
    }

    private static void WriteCount(List<byte> bytes, long count, bool extended)
    {
        if (!extended && count < 0xFFFF)
        {
            bytes.AddRange(BitConverter.GetBytes((ushort)count));
        }
        else
        {
            bytes.AddRange([0xFF, 0xFF]);
            bytes.AddRange(BitConverter.GetBytes((uint)count));
        }
    }

    private static Rule? ParseRule(byte[] bytes, ref int pos, List<ParseWarning> warnings, int ruleStart, out byte[]? descriptor)
    {
        descriptor = null;
        if (bytes.Length - pos < 5)
        {
            warnings.Add(new ParseWarning(ParseWarningKind.TruncatedRule, ruleStart,
                "Weniger als 5 Byte für einen Regel-Record übrig; Rest als Trailer bewahrt."));
            return null;
        }

        var rule = new Rule
        {
            VersionStamp = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(pos, 4))
        };
        pos += 4;

        if ((rule.VersionStamp & 0x00FFFFFF) < 1_000_000)
        {
            throw new RwzUnsupportedGenerationException(
                $"Regel mit Versionsstempel 0x{rule.VersionStamp:X} (Format vor Outlook 2002) wird nicht unterstützt.");
        }

        bool unicode = true;
        (rule.Name, int nameBytesConsumed) = ReadPrefixedString(bytes, pos, unicode);
        pos += nameBytesConsumed;

        if (bytes.Length - pos < 20 + 4)
        {
            throw new RwzFormatException("Regel-Record bei Statusfeldern abgeschnitten.");
        }

        rule.Enabled = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(pos, 4)) != 0;
        rule.RunError = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(pos + 4, 4));
        rule.ServerRule = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(pos + 8, 4));
        rule.Flags = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(pos + 12, 4));
        rule.ServerRuleId = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(pos + 16, 4));
        pos += 20;

        int dataSize = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(pos, 4));
        pos += 4;

        if (dataSize < 0 || bytes.Length - pos < dataSize)
        {
            throw new RwzFormatException($"Elementliste (Größe {dataSize}) reicht über das Dateiende hinaus.");
        }

        rule.Elements = bytes[pos..(pos + dataSize)];
        pos += dataSize;

        if (rule.Name.Length > Rule.MaxNameLength)
        {
            warnings.Add(new ParseWarning(ParseWarningKind.ElementDecodeIncomplete, ruleStart,
                $"Regelname ist {rule.Name.Length} Zeichen lang (Outlook-Limit: 255)."));
        }

        ExtractClassDescriptor(rule, warnings, ruleStart);
        descriptor = rule.DescriptorBytes;
        return rule;
    }

    private static (string value, int headerBytes) ReadPrefixedString(byte[] bytes, int pos, bool unicode)
    {
        if (pos >= bytes.Length)
        {
            throw new RwzFormatException("Unerwartetes Dateiende beim Lesen der Namenslänge.");
        }

        int length = bytes[pos];
        int headerBytes = 1;
        if (length == 0xFF)
        {
            if (pos + 3 > bytes.Length)
            {
                throw new RwzFormatException("Unerwartetes Dateiende im erweiterten Längenpräfix.");
            }

            length = BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(pos + 1, 2));
            headerBytes = 3;
            if (length == 0xFFFF)
            {
                if (pos + 7 > bytes.Length)
                {
                    throw new RwzFormatException("Unerwartetes Dateiende im 32-Bit-Längenpräfix.");
                }

                length = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(pos + 3, 4)));
                headerBytes = 7;
            }
        }

        int charBytes = length * (unicode ? 2 : 1);
        if (pos + headerBytes + charBytes > bytes.Length)
        {
            throw new RwzFormatException("Unerwartetes Dateiende beim Lesen des Regelnamens.");
        }

        var encoding = unicode ? Encoding.Unicode : Encoding.Latin1;
        var value = encoding.GetString(bytes, pos + headerBytes, charBytes);
        return (value, headerBytes + charBytes);
    }

    private static void ExtractClassDescriptor(Rule rule, List<ParseWarning> warnings, int ruleStart)
    {
        if (rule.Elements.Length < 4 || rule.Elements[2] != 0xFF || rule.Elements[3] != 0xFF)
        {
            return;
        }

        if (rule.Elements.Length < 2 + 18)
        {
            warnings.Add(new ParseWarning(ParseWarningKind.ClassDescriptorUnexpected, ruleStart,
                "Klassendeskriptor unvollständig; Block unverändert bewahrt."));
            return;
        }

        if (rule.Elements[2] == 0xFF && rule.Elements[3] == 0xFF)
        {
            rule.DescriptorBytes = rule.Elements[2..20];
            rule.Elements = [.. rule.Elements[..2], .. rule.Elements[20..]];
        }
    }

    public byte[] ToBytes()
    {
        foreach (var rule in Rules)
        {
            if (rule.Name.Length > Rule.MaxNameLength)
            {
                throw new RwzFormatException(
                    $"Regel „{rule.Name}“ überschreitet das Namenslimit von {Rule.MaxNameLength} Zeichen.");
            }
        }

        using var ms = new MemoryStream();
        using var writer = new BinaryWriter(ms);

        writer.Write(Header);
        WriteCountTo(writer, _countExtended || Rules.Count >= 0xFFFF, IsDirty ? Rules.Count : _originalCount);

        bool descriptorPlaced = false;
        for (int i = 0; i < Rules.Count; i++)
        {
            var rule = Rules[i];
            writer.Write(rule.VersionStamp);

            WritePrefixedString(writer, rule.Name, IsUnicode(rule));

            writer.Write(rule.Enabled ? 1 : 0);
            writer.Write(rule.RunError);
            writer.Write(rule.ServerRule);
            writer.Write(rule.Flags);
            writer.Write(rule.ServerRuleId);

            var elements = rule.Elements;
            if (!descriptorPlaced && ClassDescriptor is { } descriptor && elements.Length >= 2)
            {
                elements = [.. elements[..2], .. descriptor, .. elements[2..]];
                descriptorPlaced = true;
            }

            writer.Write(elements.Length);
            writer.Write(elements);
        }

        writer.Write(Trailer);
        writer.Flush();
        return ms.ToArray();
    }

    private static void WriteCountTo(BinaryWriter writer, bool extended, long count)
    {
        if (!extended && count < 0xFFFF)
        {
            writer.Write((ushort)count);
        }
        else
        {
            writer.Write((ushort)0xFFFF);
            writer.Write((uint)count);
        }
    }

    private static bool IsUnicode(Rule rule) => (rule.VersionStamp & 0x00FFFFFF) >= 1_000_000;

    private static void WritePrefixedString(BinaryWriter writer, string value, bool unicode)
    {
        if (value.Length < 0xFF)
        {
            writer.Write((byte)value.Length);
        }
        else if (value.Length < 0xFFFF)
        {
            writer.Write((byte)0xFF);
            writer.Write((ushort)value.Length);
        }
        else
        {
            writer.Write((byte)0xFF);
            writer.Write((ushort)0xFFFF);
            writer.Write((uint)value.Length);
        }

        writer.Write((unicode ? Encoding.Unicode : Encoding.Latin1).GetBytes(value));
    }

    public void Save(string path)
    {
        File.WriteAllBytes(path, ToBytes());
    }

    public void MoveRules(IReadOnlyList<int> indexes, int delta)
    {
        ArgumentNullException.ThrowIfNull(indexes);
        if (indexes.Count == 0)
        {
            return;
        }

        var ordered = indexes.Order().ToArray();
        if (delta > 0)
        {
            Array.Reverse(ordered);
        }

        foreach (int index in ordered)
        {
            int target = index + delta;
            if (target >= 0 && target < Rules.Count)
            {
                var item = Rules[index];
                Rules.RemoveAt(index);
                Rules.Insert(target, item);
            }
        }

        MarkDirty();
    }

    public void SortSelected(IReadOnlyList<int> indexes, Comparison<Rule> comparison)
    {
        ArgumentNullException.ThrowIfNull(indexes);
        ArgumentNullException.ThrowIfNull(comparison);
        if (indexes.Count < 2)
        {
            return;
        }

        int startIndex = indexes.Min();
        var selected = indexes.Order().Select(i => Rules[i]).ToList();
        foreach (int index in indexes.Order().Reverse())
        {
            Rules.RemoveAt(index);
        }

        selected.Sort(comparison);
        for (int i = 0; i < selected.Count; i++)
        {
            Rules.Insert(startIndex + i, selected[i]);
        }

        MarkDirty();
    }

    public void SortAll(Comparison<Rule> comparison)
    {
        ArgumentNullException.ThrowIfNull(comparison);
        Rules.Sort(comparison);
        MarkDirty();
    }

    public void DeleteRules(IReadOnlyList<int> indexes)
    {
        ArgumentNullException.ThrowIfNull(indexes);
        if (indexes.Count == 0)
        {
            return;
        }

        foreach (int index in indexes.Order().Reverse())
        {
            if (index >= 0 && index < Rules.Count)
            {
                Rules.RemoveAt(index);
            }
        }

        MarkDirty();
    }

    public int DuplicateRule(int index)
    {
        if (index < 0 || index >= Rules.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        var source = Rules[index];
        var copy = source.Clone();
        copy.Name = CreateUniqueName(source.Name);
        Rules.Insert(index + 1, copy);
        MarkDirty();
        return index + 1;
    }

    private string CreateUniqueName(string baseName)
    {
        for (int suffix = 2; ; suffix++)
        {
            var candidate = $"{baseName} ({suffix})";
            if (Rules.All(r => !string.Equals(r.Name, candidate, StringComparison.OrdinalIgnoreCase)))
            {
                return candidate;
            }
        }
    }

    public void RenameRule(int index, string newName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(newName);
        if (index < 0 || index >= Rules.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        var trimmed = newName.Trim();
        if (trimmed.Length > Rule.MaxNameLength)
        {
            throw new RwzFormatException($"Regelname überschreitet das Limit von {Rule.MaxNameLength} Zeichen.");
        }

        Rules[index].Name = trimmed;
        MarkDirty();
    }

    public void MoveRulesTo(IReadOnlyList<int> indexes, int targetIndex)
    {
        ArgumentNullException.ThrowIfNull(indexes);
        if (indexes.Count == 0 || targetIndex < 0 || targetIndex > Rules.Count)
        {
            return;
        }

        var items = indexes.Order().Select(i => Rules[i]).ToList();
        if (items.Count == 0)
        {
            return;
        }

        foreach (int index in indexes.Order().Reverse())
        {
            Rules.RemoveAt(index);
        }

        for (int i = 0; i < items.Count; i++)
        {
            Rules.Insert(Math.Min(targetIndex + i, Rules.Count), items[i]);
        }

        MarkDirty();
    }

    private void MarkDirty()
    {
        IsDirty = true;
    }
}
