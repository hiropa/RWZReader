using System.Text;
using RwzReader.Core;
using Xunit;

namespace RwzReader.Core.Tests;

public class ElementDecoderTests
{
    private static byte[] WordElement(string word)
    {
        var bytes = new List<byte>();
        bytes.AddRange(new byte[] { 0x01, 0x80 });
        bytes.AddRange(BitConverter.GetBytes(0x00CDu));
        bytes.AddRange(BitConverter.GetBytes(1u));
        bytes.AddRange(new byte[4]);
        bytes.Add((byte)word.Length);
        bytes.AddRange(Encoding.Unicode.GetBytes(word));
        return [.. bytes];
    }

    private static byte[] FolderElement(string folderName)
    {
        var bytes = new List<byte>();
        bytes.AddRange(new byte[] { 0x01, 0x80 });
        bytes.AddRange(BitConverter.GetBytes(0x012Cu));
        bytes.AddRange(BitConverter.GetBytes(1u));
        bytes.AddRange(new byte[4]);
        byte[] entryId = [0xAA, 0xBB, 0xCC];
        bytes.AddRange(BitConverter.GetBytes(entryId.Length));
        bytes.AddRange(entryId);
        bytes.AddRange(BitConverter.GetBytes(entryId.Length));
        bytes.AddRange(entryId);
        bytes.Add((byte)folderName.Length);
        bytes.AddRange(Encoding.Unicode.GetBytes(folderName));
        bytes.AddRange(BitConverter.GetBytes(1u));
        return [.. bytes];
    }

    private static byte[] ElementsArea(int count, params byte[][] elements)
    {
        var bytes = new List<byte>();
        bytes.AddRange(BitConverter.GetBytes((ushort)count));
        foreach (var element in elements)
        {
            bytes.AddRange(element);
        }

        return [.. bytes];
    }

    [Fact]
    public void Decode_WalksEventItemTypeAndWords()
    {
        var elements = ElementsArea(4,
            SimpleElement(0x0190, new byte[] { 0x01, 0x00, 0x00, 0x00 }),
            SimpleElement(0x0064, new byte[] { 0x01, 0x00, 0x00, 0x00 }),
            WordElement("Rechnung"),
            FolderElement("Postfach"));

        var result = ElementDecoder.Decode(elements, RwzTestStreamBuilder.ModernVersionStamp);

        Assert.True(result.Complete);
        Assert.Equal(4, result.Elements.Count);
        Assert.Equal("nach Eingang", result.Elements[0].Summary);
        Assert.Equal(ElementGroup.Mandatory, result.Elements[0].Group);
        Assert.Equal("„Rechnung“", result.Elements[2].Summary);
        Assert.Contains("Postfach", result.Elements[3].Summary);
    }

    [Fact]
    public void Decode_UnknownParameter_StopsGracefully()
    {
        var elements = ElementsArea(2,
            SimpleElement(0x0190, new byte[] { 0x01, 0x00, 0x00, 0x00 }),
            [0x01, 0x80, 0xEE, 0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0xFF, 0xFF]);

        var result = ElementDecoder.Decode(elements, RwzTestStreamBuilder.ModernVersionStamp);

        Assert.False(result.Complete);
        Assert.Equal(2, result.Elements.Count);
        Assert.Contains(result.Elements, e => e.Identifier == 0x00EE);
    }

    [Fact]
    public void Decode_TruncatedElementList_IsNotComplete()
    {
        var elements = new byte[] { 0x02, 0x00, 0x01, 0x80 };

        var result = ElementDecoder.Decode(elements, RwzTestStreamBuilder.ModernVersionStamp);

        Assert.False(result.Complete);
    }

    private static byte[] SimpleElement(uint identifier, byte[] parameter)
    {
        var bytes = new List<byte>();
        bytes.AddRange(new byte[] { 0x01, 0x80 });
        bytes.AddRange(BitConverter.GetBytes(identifier));
        bytes.AddRange(BitConverter.GetBytes(parameter is null ? 0u : 1u));
        if (parameter is not null)
        {
            bytes.AddRange(new byte[4]);
            bytes.AddRange(parameter);
        }

        return [.. bytes];
    }
}
