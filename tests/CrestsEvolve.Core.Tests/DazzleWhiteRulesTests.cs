using CrestsEvolve.Features.Tools.Blue;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class DazzleWhiteRulesTests
{
    [Theory]
    [InlineData(true, true, "Dazzle Bind Upgraded")]
    [InlineData(true, false, "Dazzle Bind Upgraded")]
    [InlineData(false, true, "Dazzle Bind")]
    [InlineData(false, false, null)]
    public void SelectDefinitionName_UpgradedWins(bool upgraded, bool baseEquipped, string? expected)
    {
        Assert.Equal(expected, DazzleWhiteRules.SelectDefinitionName(upgraded, baseEquipped));
    }
}
