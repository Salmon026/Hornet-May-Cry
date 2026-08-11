using CrestsEvolve.GameInterop;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class ToolEquipsSnapshotTests
{
    [Fact]
    public void FormatSlots_NullAndEmpty_UsesPlaceholders()
    {
        Assert.Equal("hunter: [<no-slots>]", ToolEquipsSnapshot.FormatSlots("hunter", null));
        Assert.Equal("hunter: [<empty>, A, <empty>]", ToolEquipsSnapshot.FormatSlots("hunter", new string?[] { null, "A", "" }));
    }

    [Fact]
    public void FindIssues_NoIssues_ReturnsEmpty()
    {
        var issues = ToolEquipsSnapshot.FindIssues("hunter", new string?[] { "A", "B", null }, 3);

        Assert.Empty(issues);
    }

    [Fact]
    public void FindIssues_DuplicateTool_ReportsSlot()
    {
        var issues = ToolEquipsSnapshot.FindIssues("hunter", new string?[] { "A", "B", "A" }, 3);

        var issue = Assert.Single(issues);
        Assert.Contains("duplicate tool 'A'", issue);
    }

    [Fact]
    public void FindIssues_SlotCountAboveExpected_ReportsOverflow()
    {
        var issues = ToolEquipsSnapshot.FindIssues("hunter", new string?[] { "A", "B", "C", "D" }, 3);

        Assert.Contains(issues, i => i.Contains("slot count 4 > expected 3"));
    }

    [Fact]
    public void FindIssues_NullSlots_ReturnsEmpty()
    {
        Assert.Empty(ToolEquipsSnapshot.FindIssues("hunter", null, 3));
    }
}
