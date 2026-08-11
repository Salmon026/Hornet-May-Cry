using CrestsEvolve.Core.Health;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class BlueHealthTintResolverTests
{
    [Theory]
    [InlineData("Warrior", false, BlueHealthTintKind.Red)]
    [InlineData("Beast", false, BlueHealthTintKind.Red)]
    [InlineData("Witch", false, BlueHealthTintKind.Green)]
    [InlineData("Hunter", false, BlueHealthTintKind.None)]
    [InlineData("Warrior", true, BlueHealthTintKind.None)]
    [InlineData("Witch", true, BlueHealthTintKind.None)]
    public void Resolve_MapsCrestAndPoison(string crest, bool isPoison, BlueHealthTintKind expected)
    {
        Assert.Equal(expected, BlueHealthTintResolver.Resolve(crest, isPoison));
    }
}
