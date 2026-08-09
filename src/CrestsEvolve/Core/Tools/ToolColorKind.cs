namespace CrestsEvolve.Core.Tools;

/// <summary>
/// 工具颜色类型（与游戏 ToolItemType 的 Red/Blue/Yellow/Skill 一一对应）。
/// Core 层只使用本枚举，游戏类型只允许出现在 GameInterop。
/// </summary>
public enum ToolColorKind
{
    Red,
    Blue,
    Yellow,
    Skill
}
