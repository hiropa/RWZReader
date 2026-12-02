using System.Buffers.Binary;
using System.Text;

namespace RwzReader.Core;

/// <summary>
/// Best-effort decoder for the element list of a rule. Unknown parameter layouts stop the walk;
/// the underlying bytes are never modified.
/// </summary>
public static class ElementDecoder
{
    private const uint ClassTagNew = 0xFFFF;
    private const uint ClassTagReference = 0x8001;

    public sealed record DecodeResult(IReadOnlyList<ElementInfo> Elements, bool Complete);

    public static DecodeResult Decode(byte[] elements, uint ruleVersionStamp)
    {
        List<ElementInfo> result = [];
        if (elements.Length < 2)
        {
            return new DecodeResult(result, true);
        }

        try
        {
            var reader = new ByteReader(elements);
            long elementCount = reader.ReadCount();
            bool unicode = (ruleVersionStamp & 0x00FFFFFF) >= 1_000_000;

            for (long i = 0; i < elementCount; i++)
            {
                uint tag = reader.ReadUInt16();
                if (tag == ClassTagNew)
                {
                    reader.Skip(16);
                    tag = ClassTagReference;
                }
                else if (tag == 0)
                {
                    result.Add(new ElementInfo(0, "Leerer Slot", ElementGroup.Unknown, null));
                    continue;
                }

                uint identifier = reader.ReadUInt32();
                uint parameterCount = reader.ReadUInt32();
                string? summary = null;
                bool decodable = TryDecodeParameters(reader, identifier, parameterCount, unicode, ref summary);
                var (label, group) = ElementNames.Get(identifier);
                result.Add(new ElementInfo(identifier, label, group, summary));

                if (!decodable)
                {
                    if (i < elementCount - 1)
                    {
                        result.Add(new ElementInfo(0, "… weitere Elemente (Layout unbekannt)", ElementGroup.Unknown, null));
                    }

                    return new DecodeResult(result, false);
                }
            }

            return new DecodeResult(result, true);
        }
        catch (EndOfDataException)
        {
            result.Add(new ElementInfo(0, "… Elementliste endet unerwartet", ElementGroup.Unknown, null));
            return new DecodeResult(result, false);
        }
    }

    private static bool TryDecodeParameters(ByteReader reader, uint identifier, uint parameterCount, bool unicode, ref string? summary)
    {
        var summaries = new List<string>();
        for (uint i = 0; i < parameterCount; i++)
        {
            reader.Skip(4);

            switch (identifier)
            {
                case 0x0190:
                    uint eventFlags = reader.ReadUInt32();
                    summaries.Add(DescribeEvent(eventFlags));
                    break;
                case 0x0064:
                    reader.Skip(4);
                    break;
                case 0x00D2 or 0x0137:
                    summaries.Add(DescribeImportance(reader.ReadUInt32()));
                    break;
                case 0x00D3 or 0x0138:
                    summaries.Add(DescribeSensitivity(reader.ReadUInt32()));
                    break;
                case 0x013E:
                    summaries.Add($"{reader.ReadUInt32()} Minute(n) verzögern");
                    break;
                case 0x0145:
                    summaries.Add($"+{reader.ReadUInt32()} Relevanz");
                    break;
                case 0x0150:
                    summaries.Add($"Farbe {reader.ReadUInt32()}");
                    break;
                case 0x00E0 or 0x020C:
                    uint min = reader.ReadUInt32();
                    uint max = reader.ReadUInt32();
                    summaries.Add($"Größe {min:N0}–{max:N0} KB");
                    break;
                case 0x00CD or 0x00CE or 0x00CF or 0x00E5 or 0x00E6 or 0x00E8 or 0x00F5
                    or 0x01F9 or 0x01FA or 0x01FB or 0x0211 or 0x0212 or 0x0213 or 0x0219:
                    summaries.Add($"„{reader.ReadString(unicode)}“");
                    break;
                case 0x00D7 or 0x0133 or 0x0203:
                    summaries.Add(reader.ReadString(unicode));
                    break;
                case 0x012F or 0x0130 or 0x0136 or 0x0149 or 0x014D:
                    summaries.Add(reader.ReadString(unicode));
                    break;
                case 0x012C or 0x0139:
                {
                    string folder = DescribeFolder(reader, unicode);
                    summaries.Add(folder);
                    break;
                }
                case 0x00CB or 0x00CC or 0x00DA or 0x00DB or 0x012E or 0x013C or 0x0144 or 0x0147 or 0x01F7 or 0x01F8:
                    summaries.Add(DescribeAddressList(reader, unicode));
                    break;
                default:
                    return false;
            }
        }

        summary = summaries.Count > 0 ? string.Join("; ", summaries) : null;
        return true;
    }

    private static string DescribeEvent(uint flags) => flags switch
    {
        0x01 => "nach Eingang",
        0x04 => "nach Senden",
        0x08 => "nach Serverempfang",
        _ => $"Ereignis 0x{flags:X}",
    };

    private static string DescribeImportance(uint value) => value switch
    {
        0 => "niedrig",
        1 => "normal",
        2 => "hoch",
        _ => $"Wichtigkeit {value}",
    };

    private static string DescribeSensitivity(uint value) => value switch
    {
        0 => "normal",
        1 => "persönlich",
        2 => "privat",
        3 => "vertraulich",
        _ => $"Vertraulichkeit {value}",
    };

    private static string DescribeFolder(ByteReader reader, bool unicode)
    {
        reader.SkipCountedEntryId();
        reader.SkipCountedEntryId();
        string folderName = reader.ReadString(unicode);
        reader.Skip(4);
        return string.IsNullOrWhiteSpace(folderName) ? "in Ordner (unbekannt)" : $"in Ordner „{folderName}“";
    }

    private static string DescribeAddressList(ByteReader reader, bool unicode)
    {
        uint entries = reader.ReadUInt32();
        List<string> names = [];
        for (uint i = 0; i < entries; i++)
        {
            reader.Skip(4);
            uint values = reader.ReadUInt32();
            uint blockSize = reader.ReadUInt32();
            int propsStart = reader.Position;
            for (uint v = 0; v < values; v++)
            {
                uint propTag = reader.ReadUInt32();
                reader.Skip(4);
                uint lowType = propTag & 0xFFFF;
                switch (lowType)
                {
                    case 0x001F:
                    {
                        uint offset = reader.ReadUInt32();
                        reader.Skip(4);
                        names.Add(reader.ReadNullTerminatedUnicode(propsStart + (int)offset));
                        break;
                    }
                    case 0x001E:
                    {
                        uint offset = reader.ReadUInt32();
                        reader.Skip(4);
                        names.Add(reader.ReadNullTerminatedAnsi(propsStart + (int)offset));
                        break;
                    }
                    case 0x0102:
                    {
                        reader.Skip(8);
                        break;
                    }
                    default:
                        reader.Skip(8);
                        break;
                }
            }

            reader.Skip(checked((int)blockSize - 16 * (int)values));
        }

        reader.Skip(8); // MatchAny, IsCc
        return names.Count > 0 ? string.Join("; ", names) : "(Personen)";
    }

    private sealed class EndOfDataException : Exception
    {
    }

    private sealed class ByteReader(byte[] data)
    {
        public int Position { get; private set; }

        private void Ensure(int count)
        {
            if (Position + count > data.Length)
            {
                throw new EndOfDataException();
            }
        }

        public uint ReadUInt16()
        {
            Ensure(2);
            uint value = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(Position, 2));
            Position += 2;
            return value;
        }

        public uint ReadUInt32()
        {
            Ensure(4);
            uint value = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(Position, 4));
            Position += 4;
            return value;
        }

        public long ReadCount()
        {
            uint count16 = ReadUInt16();
            if (count16 != 0xFFFF)
            {
                return count16;
            }

            return ReadUInt32();
        }

        public void Skip(int count)
        {
            Ensure(count);
            Position += count;
        }

        public void SkipCountedEntryId()
        {
            uint size = ReadUInt32();
            Skip(checked((int)size));
        }

        public string ReadString(bool unicode)
        {
            Ensure(1);
            int length = data[Position];
            Position += 1;
            if (length == 0xFF)
            {
                length = (int)ReadUInt16();
                if (length == 0xFFFF)
                {
                    length = (int)ReadUInt32();
                }
            }

            int byteCount = length * (unicode ? 2 : 1);
            Ensure(byteCount);
            var value = (unicode ? Encoding.Unicode : Encoding.Latin1).GetString(data, Position, byteCount);
            Position += byteCount;
            return value;
        }

        public string ReadNullTerminatedUnicode(int offset)
        {
            int start = offset;
            while (offset + 2 <= data.Length && (data[offset] != 0 || data[offset + 1] != 0))
            {
                offset += 2;
            }

            return Encoding.Unicode.GetString(data, start, offset - start);
        }

        public string ReadNullTerminatedAnsi(int offset)
        {
            int start = offset;
            while (offset < data.Length && data[offset] != 0)
            {
                offset++;
            }

            return Encoding.Latin1.GetString(data, start, offset - start);
        }
    }
}
