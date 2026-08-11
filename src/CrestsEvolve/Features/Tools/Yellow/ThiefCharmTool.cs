namespace CrestsEvolve.Features.Tools.Yellow;

/// <summary>
/// Thief Charm (yellow) level definitions, from xlsx row 37.
/// Level 1 = vanilla; levels 2/3 raise enemy geo drops; white slot prevents geo loss on hit.
/// </summary>
public static class ThiefCharmTool
{
    public static ToolDefinition Definition { get; } = new(
        Name: "Thief Charm",
        IsBlue: false,
        Level1Effect: "敌人掉落念珠增加：普通念珠+40%、壳念珠+30%、珍珠+20%（向上取整，掉落呈白色高亮）。/ 受击时30%概率损失3–5%持有念珠（上限10–20颗）；多段攻击按整体30%概率、损失6–10%（上限15–30颗）；部分损失掉在地上可捡回。窃蝇不会主动攻击Hornet。",
        Level2Effect: "敌人掉落念珠增加：普通念珠+80%、壳念珠+60%、珍珠+40%。",
        Level3Effect: "敌人掉落念珠增加：普通念珠+160%、壳念珠+120%、珍珠+80%。",
        Level2Effects: new ToolEffectSpec(
            ThiefSmallGeoIncrease: 0.8,
            ThiefMedGeoIncrease: 0.6,
            ThiefLargeGeoIncrease: 0.4),
        Level3Effects: new ToolEffectSpec(
            ThiefSmallGeoIncrease: 1.6,
            ThiefMedGeoIncrease: 1.2,
            ThiefLargeGeoIncrease: 0.8),
        WhiteSlotEffects: new ToolEffectSpec(ThiefWhiteNoLoss: true));
}
