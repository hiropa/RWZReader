using System.Buffers.Binary;
using System.Text;
using RwzReader.Core;
using Xunit;

namespace RwzReader.Core.Tests;

public class ParseRoundTripTests
{
    [Fact]
    public void Parse_ReadsHeaderCountAndNames()
    {
        var bytes = RwzTestStreamBuilder.Build(
            ("Regel A", true),
            ("Regel B", false),
            ("Regel C", true));

        var stream = RulesStream.Parse(bytes);

        Assert.Equal(3, stream.Rules.Count);
        Assert.Equal("Regel A", stream.Rules[0].Name);
        Assert.Equal("Regel B", stream.Rules[1].Name);
        Assert.Equal("Regel C", stream.Rules[2].Name);
        Assert.True(stream.Rules[0].Enabled);
        Assert.False(stream.Rules[1].Enabled);
        Assert.True(stream.Rules[2].Enabled);
        Assert.Empty(stream.Warnings);
    }

    [Fact]
    public void RoundTrip_UnmodifiedStream_IsByteIdentical()
    {
        var bytes = RwzTestStreamBuilder.Build(
            ("Alpha", true),
            ("Beta", false),
            ("Gamma", true));

        var stream = RulesStream.Parse(bytes);

        Assert.True(bytes.AsSpan().SequenceEqual(stream.ToBytes()));
    }

    [Fact]
    public void RoundTrip_WithUnknownBytesInElementList_PreservesThem()
    {
        var bytes = RwzTestStreamBuilder.Build(("X", true), ("Y", true));
        byte[] noise = [0xDE, 0xAD, 0xBE, 0xEF, 0x42];
        noise.CopyTo(bytes, 0x60);

        var stream = RulesStream.Parse(bytes);

        Assert.True(bytes.AsSpan().SequenceEqual(stream.ToBytes()));
    }

    [Fact]
    public void ClassDescriptor_IsStrippedFromFirstRuleAndReappliedOnWrite()
    {
        var bytes = RwzTestStreamBuilder.Build(("Eins", true), ("Zwei", true));
        var stream = RulesStream.Parse(bytes);

        Assert.NotNull(stream.ClassDescriptor);
        Assert.Equal(0x01, stream.Rules[0].Elements[2]);

        Assert.True(bytes.AsSpan().SequenceEqual(stream.ToBytes()));
    }

    [Fact]
    public void ClassDescriptor_MovesToNewFirstRule_AfterReorder()
    {
        var bytes = RwzTestStreamBuilder.Build(("Eins", true), ("Zwei", true), ("Drei", true));
        var stream = RulesStream.Parse(bytes);

        stream.MoveRules([0], 2);

        var rewritten = stream.ToBytes();
        var reparsed = RulesStream.Parse(rewritten);

        Assert.Equal("Zwei", reparsed.Rules[0].Name);
        Assert.NotNull(reparsed.ClassDescriptor);
        Assert.True(rewritten.AsSpan().SequenceEqual(reparsed.ToBytes()));
    }

    [Fact]
    public void Parse_TruncatedFile_ProducesWarningAndPreservesParsedRules()
    {
        var bytes = RwzTestStreamBuilder.Build(("Eins", true), ("Zwei", true));
        var truncated = bytes[..(bytes.Length - 25)];

        var stream = RulesStream.Parse(truncated);

        Assert.Equal(1, stream.Rules.Count);
        Assert.Equal("Eins", stream.Rules[0].Name);
        Assert.Contains(stream.Warnings, w => w.Kind == ParseWarningKind.TruncatedRule);
    }

    [Fact]
    public void Parse_FileTooShort_Throws()
    {
        Assert.Throws<RwzFormatException>(() => RulesStream.Parse([1, 2, 3]));
    }

    [Fact]
    public void Parse_OldGeneration_ThrowsWithClearMessage()
    {
        var bytes = new byte[80];
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(0x2C, 2), 1);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(0x2E, 4), 970_812u);

        var exception = Assert.Throws<RwzUnsupportedGenerationException>(() => RulesStream.Parse(bytes));
        Assert.Contains("2002", exception.Message);
    }

    [Fact]
    public void SaveAndLoad_WorksOnDisk()
    {
        var path = Path.Combine(Path.GetTempPath(), $"rwz-{Guid.NewGuid():N}.rwz");
        try
        {
            var stream = RulesStream.Parse(RwzTestStreamBuilder.Build(("A", true), ("B", false)));
            stream.Save(path);

            var reloaded = RulesStream.Load(path);
            Assert.Equal(2, reloaded.Rules.Count);
            Assert.False(reloaded.Rules[1].Enabled);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void RoundTrip_LongNames_Survive()
    {
        var longName = new string('N', 255);
        var bytes = RwzTestStreamBuilder.Build((longName, true), ("Zwei", true));

        var stream = RulesStream.Parse(bytes);

        Assert.Equal(255, stream.Rules[0].Name.Length);
        Assert.True(bytes.AsSpan().SequenceEqual(stream.ToBytes()));
    }
}

public class RealSampleRoundTripTests
{
    [Fact]
    public void RoundTrip_AllRealSamples_AreByteIdentical()
    {
        var assemblyDirectory = Path.GetDirectoryName(typeof(RealSampleRoundTripTests).Assembly.Location)!;
        var directory = Path.Combine(assemblyDirectory, "TestData");
        var files = Directory.Exists(directory)
            ? Directory.EnumerateFiles(directory, "*.rwz").Order().ToList()
            : [];

        Assert.NotEmpty(files);

        var modernFiles = 0;
        foreach (var path in files)
        {
            var bytes = File.ReadAllBytes(path);
            RulesStream stream;
            try
            {
                stream = RulesStream.Parse(bytes);
            }
            catch (RwzUnsupportedGenerationException)
            {
                continue;
            }

            modernFiles++;
            Assert.Empty(stream.Warnings);
            Assert.True(bytes.AsSpan().SequenceEqual(stream.ToBytes()), $"Round-Trip nicht byte-identisch: {Path.GetFileName(path)}");
        }

        Assert.True(modernFiles > 0, "Keine modernen RWZ-Beispieldateien gefunden.");
    }
}
