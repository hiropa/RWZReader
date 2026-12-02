using System.Text;

namespace RwzReader.Core.Tests;

public static class RwzTestStreamBuilder
{
    private static readonly byte[] ClassDescriptor = [0xFF, 0xFF, 0x00, 0x00, 0x0C, 0x00, 0x43, 0x52, 0x75, 0x6C, 0x65, 0x45, 0x6C, 0x65, 0x6D, 0x65, 0x6E, 0x74];

    private static readonly byte[] ClassTagReference = [0x01, 0x80];

    public const uint ModernVersionStamp = 0x00140000;

    public static byte[] Header() => [0x80, 0x4F, 0x12, 0x00, 0x80, 0x4F, 0x12, 0x06,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x01, 0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00];

    public static byte[] Trailer() => [0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00];

    public static byte[] SimpleElement(uint identifier, byte[]? parameter)
    {
        var bytes = new List<byte>();
        bytes.AddRange(ClassTagReference);
        bytes.AddRange(BitConverter.GetBytes(identifier));
        bytes.AddRange(BitConverter.GetBytes(parameter is null ? 0u : 1u));
        if (parameter is not null)
        {
            bytes.AddRange(new byte[4]);
            bytes.AddRange(parameter);
        }

        return [.. bytes];
    }

    public static byte[] Elements(int elementCount = 2)
    {
        var bytes = new List<byte>();
        bytes.AddRange(BitConverter.GetBytes((ushort)elementCount));
        bytes.AddRange(SimpleElement(0x0190, [0x01, 0x00, 0x00, 0x00]));
        bytes.AddRange(SimpleElement(0x0064, [0x01, 0x00, 0x00, 0x00]));
        return [.. bytes];
    }

    public static byte[] SerializeRule(string name, bool enabled, uint versionStamp, byte[] elements, bool isFirstRule)
    {
        var bytes = new List<byte>();
        bytes.AddRange(BitConverter.GetBytes(versionStamp));
        if (name.Length < 0xFF)
        {
            bytes.Add((byte)name.Length);
        }
        else
        {
            bytes.Add(0xFF);
            bytes.AddRange(BitConverter.GetBytes((ushort)name.Length));
        }

        bytes.AddRange(Encoding.Unicode.GetBytes(name));
        bytes.AddRange(BitConverter.GetBytes(enabled ? 1 : 0));
        bytes.AddRange(BitConverter.GetBytes(0u));
        bytes.AddRange(BitConverter.GetBytes(0u));
        bytes.AddRange(BitConverter.GetBytes(0u));
        bytes.AddRange(BitConverter.GetBytes(0u));

        var data = new List<byte>(elements);
        if (isFirstRule)
        {
            data.InsertRange(2, ClassDescriptor);
        }

        bytes.AddRange(BitConverter.GetBytes(data.Count));
        bytes.AddRange(data);
        return [.. bytes];
    }

    public static byte[] Build(params (string Name, bool Enabled)[] rules)
    {
        var bytes = new List<byte>();
        bytes.AddRange(Header());
        bytes.AddRange(BitConverter.GetBytes((ushort)rules.Length));
        for (int i = 0; i < rules.Length; i++)
        {
            bytes.AddRange(SerializeRule(rules[i].Name, rules[i].Enabled, ModernVersionStamp, Elements(), i == 0));
        }

        bytes.AddRange(Trailer());
        return [.. bytes];
    }
}
