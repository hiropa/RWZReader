using RwzReader.Core;
using Xunit;

namespace RwzReader.Core.Tests;

public class OperationsTests
{
    private static RulesStream Stream(params string[] names)
    {
        var rules = names.Select(n => (n, true)).ToArray();
        return RulesStream.Parse(RwzTestStreamBuilder.Build(rules));
    }

    [Fact]
    public void MoveRules_MovesSingleRule()
    {
        var stream = Stream("A", "B", "C");

        stream.MoveRules([2], -2);

        Assert.Equal(["C", "A", "B"], stream.Rules.Select(r => r.Name));
    }

    [Fact]
    public void MoveRules_MovesBlockDown()
    {
        var stream = Stream("A", "B", "C", "D", "E");

        stream.MoveRules([0, 1, 2], 2);

        Assert.Equal(["D", "E", "A", "B", "C"], stream.Rules.Select(r => r.Name));
    }

    [Fact]
    public void MoveRules_ClampsAtBounds()
    {
        var stream = Stream("A", "B");

        stream.MoveRules([0], -5);
        Assert.Equal(["A", "B"], stream.Rules.Select(r => r.Name));

        stream.MoveRules([1], 5);
        Assert.Equal(["A", "B"], stream.Rules.Select(r => r.Name));
    }

    [Fact]
    public void SortSelected_KeepsUnselectedPositions()
    {
        var stream = Stream("D", "A", "C", "B", "E");

        stream.SortSelected([0, 1, 2, 3], (x, y) => string.CompareOrdinal(x.Name, y.Name));

        Assert.Equal(["A", "B", "C", "D", "E"], stream.Rules.Select(r => r.Name));
    }

    [Fact]
    public void SortSelected_SortsOnlySelectedRange()
    {
        var stream = Stream("Z", "Y", "X", "W");

        stream.SortSelected([1, 2], (x, y) => string.CompareOrdinal(x.Name, y.Name));

        Assert.Equal(["Z", "X", "Y", "W"], stream.Rules.Select(r => r.Name));
    }

    [Fact]
    public void DeleteRules_UpdatesCountAndKeepsRoundTrip()
    {
        var bytes = RwzTestStreamBuilder.Build(("A", true), ("B", true), ("C", true));
        var stream = RulesStream.Parse(bytes);

        stream.DeleteRules([1]);

        var rewritten = stream.ToBytes();
        var reparsed = RulesStream.Parse(rewritten);

        Assert.Equal(2, reparsed.Rules.Count);
        Assert.Equal(["A", "C"], reparsed.Rules.Select(r => r.Name));
        Assert.Equal(2, reparsed.Rules.Count);
    }

    [Fact]
    public void DuplicateRule_InsertsCopyWithUniqueNameAndCleanFlags()
    {
        var bytes = RwzTestStreamBuilder.Build(("A", true), ("B", true));
        var stream = RulesStream.Parse(bytes);

        int newIndex = stream.DuplicateRule(0);

        Assert.Equal(1, newIndex);
        Assert.Equal("A (2)", stream.Rules[1].Name);
        Assert.Equal(0u, stream.Rules[1].Flags);
        Assert.Equal(0u, stream.Rules[1].ServerRuleId);
        Assert.Equal(0u, stream.Rules[1].RunError);

        var reparsed = RulesStream.Parse(stream.ToBytes());
        Assert.Equal(["A", "A (2)", "B"], reparsed.Rules.Select(r => r.Name));
    }

    [Fact]
    public void DuplicateRule_CreatesUniqueNames()
    {
        var stream = Stream("A", "B");

        stream.DuplicateRule(0);
        stream.DuplicateRule(0);

        Assert.Equal(["A", "A (3)", "A (2)", "B"], stream.Rules.Select(r => r.Name));
    }

    [Fact]
    public void RenameRule_UpdatesName()
    {
        var stream = Stream("A", "B");

        stream.RenameRule(1, "  Neu  ");

        Assert.Equal("Neu", stream.Rules[1].Name);
    }

    [Fact]
    public void SetEnabled_FlipsStatusByte()
    {
        var stream = Stream("A", "B");

        stream.Rules[0].Enabled = false;

        var reparsed = RulesStream.Parse(stream.ToBytes());
        Assert.False(reparsed.Rules[0].Enabled);
        Assert.True(reparsed.Rules[1].Enabled);
    }

    [Fact]
    public void RenameRule_TooLongName_Throws()
    {
        var stream = Stream("A");

        Assert.Throws<RwzFormatException>(() => stream.RenameRule(0, new string('x', 256)));
    }

    [Fact]
    public void MoveAndSort_RoundTripsByteIdentical_ExceptOrder()
    {
        var bytes = RwzTestStreamBuilder.Build(("A", true), ("B", false), ("C", true));
        var stream = RulesStream.Parse(bytes);

        stream.MoveRules([0], 1);
        var rewritten = stream.ToBytes();
        var reparsed = RulesStream.Parse(rewritten);

        Assert.Equal(["B", "A", "C"], reparsed.Rules.Select(r => r.Name));
        Assert.True(rewritten.AsSpan().SequenceEqual(reparsed.ToBytes()));
    }
}
