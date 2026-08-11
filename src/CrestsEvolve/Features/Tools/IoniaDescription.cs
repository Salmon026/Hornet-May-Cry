namespace CrestsEvolve.Features.Tools;

/// <summary>
/// 白色工具显示名与描述文案（艾欧尼亚 + 5 个白色被动工具）。
/// 语言文件键与 WhiteToolSystem AddTool 传入的 LocalisedString 一致。
/// </summary>
public static class IoniaDescription
{
    public sealed record TextEntry(string Sheet, string Key, string Text);

    public const string Sheet = "Mods.local.crestsevolve";

    public const string Text =
        "艾欧尼亚：白色工具，佩戴后激活全部纹章被动；同时保留骰子白显示等专属逻辑。\n" +
        "亡者之怒：白色工具，作为全部亡怒效果（普通亡怒 + 超级亡怒/亡怒plus）的门控。\n" +
        "征服者（猎手）：每次普攻+1层，5秒无普攻-1层，平A刷新CD；满12层蓝黄工具+1级。\n" +
        "致命节奏（漫游者）：非法术伤害叠层，每层攻速+6%，满6层距离+25%，每6秒无伤害-1层。\n" +
        "电刑（建筑师）：15秒+1层，伤害+1层，满3层下一击燃爆。\n" +
        "强攻（收割者）：强化前4秒丝球掉率15/50/35，之后恢复；强化期丝球自动收集，蓄力斩1.6。\n" +
        "丛刃（收割者）：每10秒获得3/3充能，充能期攻速+30%，3次普攻消耗完。\n" +
        "火刀（收割者）：挥刀窗口叠层；3层拼刀/冲刺/蓄力燃爆，普攻耗1层。\n" +
        "掠食者（野兽）：10秒计时，满层蓄力攻击伤害×1.2+无敌+回血转红血。\n" +
        "黑暗收割（野兽）：击杀+4秒强化（上限10秒），受伤不打断，下劈无敌。\n" +
        "不灭之握（女巫）：普攻叠层，每3秒-1层；满4层下一次普攻伤害×1.3并+1绿血；层数>0下劈×1.5。\n" +
        "迅捷步伐（女巫）：冲刺叠层，偶数层冲刺无敌；满10层攻击+1绿血和3秒跳蚤蜜酿。\n" +
        "先攻（建筑师）：10秒计时，满层攻击后获得与伤害等额的碎片；补弹时修复其他纹章工具。\n" +
        "奥术彗星（萨满）：10秒计时，满层技能命中召唤蓝色灵火；法术击杀获得8秒跳蚤蜜酿（相位猛冲）。\n" +
        "国王之魂：蓝色工具等级+1；虚空之心：蓝色工具等级+1（同色可叠加）。\n" +
        "编织者之歌：黄色工具等级+1；蜂巢之血：黄色工具等级+1（同色可叠加）。";

    public static readonly IReadOnlyList<TextEntry> Entries = new[]
    {
        new TextEntry(Sheet, "Ionia", "艾欧尼亚"),
        new TextEntry(Sheet, "IoniaDesc", Text),
        new TextEntry(Sheet, "Fury of the Fallen", "亡者之怒"),
        new TextEntry(Sheet, "Fury of the FallenDesc", Text),
        new TextEntry(Sheet, "Void Heart", "虚空之心"),
        new TextEntry(Sheet, "Void HeartDesc", "佩戴后蓝色工具等级+1。"),
        new TextEntry(Sheet, "Hiveblood", "蜂巢之血"),
        new TextEntry(Sheet, "HivebloodDesc", "佩戴后黄色工具等级+1。"),
        new TextEntry(Sheet, "Kingsoul", "国王之魂"),
        new TextEntry(Sheet, "KingsoulDesc", "佩戴后蓝色工具等级+1。"),
        new TextEntry(Sheet, "Weaversong", "编织者之歌"),
        new TextEntry(Sheet, "WeaversongDesc", "佩戴后黄色工具等级+1。"),
    };
}
