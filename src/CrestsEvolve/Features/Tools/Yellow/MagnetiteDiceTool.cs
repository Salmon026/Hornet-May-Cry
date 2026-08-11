namespace CrestsEvolve.Features.Tools.Yellow;

/// <summary>
/// Magnetite Dice (yellow) level definitions, from xlsx row 32.
/// Level 1 = vanilla; levels 2/3 and white slot are wired in BlueToolEffectPatches + MagnetiteDiceMagnetPatch.
/// </summary>
public static class MagnetiteDiceTool
{
    public static ToolDefinition Definition { get; } = new(
        Name: "Magnetite Dice",
        IsBlue: false,
        Level1Effect: "每次受击累计+2.02%格挡率，成功格挡后重置为0%，上限10.1%；格挡时仍受击退。/ 搭配漫游者纹章时暴击率由2%提升至2.2%，并加快磁石胸针触发。",
        Level2Effect: "每次受击累计+4%格挡率，成功格挡后重置为0%，上限20%；佩戴任意纹章暴击率+4%（漫游者+9丝线再+2%），并大幅加快磁石胸针触发（吸引延迟减半）。",
        Level3Effect: "每次受击累计+8%格挡率，成功格挡后重置为0%，上限40%；佩戴任意纹章暴击率+8%（漫游者+9丝线再+2%），并使磁石胸针瞬间触发，念珠瞬间飞回。",
        Level2Effects: new ToolEffectSpec(
            LuckyDiceBlockPerHit: 4,
            LuckyDiceCritChance: 0.04,
            LuckyDiceWandererCritBonus: 0.02,
            LuckyDiceMagnetDelayFactor: 0.5),
        Level3Effects: new ToolEffectSpec(
            LuckyDiceBlockPerHit: 8,
            LuckyDiceCritChance: 0.08,
            LuckyDiceWandererCritBonus: 0.02,
            LuckyDiceMagnetDelayFactor: 0.0,
            LuckyDiceMagnetInstant: true),
        WhiteSlotEffects: new ToolEffectSpec(LuckyDiceWhiteNoReset: true));
}
