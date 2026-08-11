namespace CrestsEvolve.Features.Tools.Yellow;

/// <summary>
/// Barbed Wire (yellow) level definitions, from xlsx row 29.
/// Level 1 = vanilla; levels 2/3 and white slot are wired in BlueToolEffectPatches.
/// </summary>
public static class BarbedWireTool
{
    public static ToolDefinition Definition { get; } = new(
        Name: "Barbed Wire",
        IsBlue: false,
        Level1Effect: "针刺（含蓄力斩）伤害+25%并取整：基础5/9/13/17/21→6/11/16/21/26；受到的几乎所有伤害翻倍（虚空伤害固定为2格、山风寒冷伤害不翻倍）。/ 只影响针刺本身，不影响丝技能。",
        Level2Effect: "针刺伤害+50%并取整；受到的几乎所有伤害翻2倍（×3）。/ 只影响针刺本身，不影响丝技能。",
        Level3Effect: "针刺伤害+100%并取整；受到的几乎所有伤害翻4倍（×5）。/ 只影响针刺本身，不影响丝技能。",
        Level2Effects: new ToolEffectSpec(
            BarbedWireDamageDealtMultiplier: 1.5,
            BarbedWireDamageTakenMultiplier: 3.0),
        Level3Effects: new ToolEffectSpec(
            BarbedWireDamageDealtMultiplier: 2.0,
            BarbedWireDamageTakenMultiplier: 5.0),
        WhiteSlotEffects: new ToolEffectSpec(BarbedWireWhiteNoDamageTakenMultiplier: true));
}
