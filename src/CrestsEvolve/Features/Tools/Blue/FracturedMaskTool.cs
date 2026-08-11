namespace CrestsEvolve.Features.Tools.Blue;

/// <summary>
/// Fractured Mask（蓝）等级定义。
/// 等级 1 = 原版效果；等级 2/3 = 待实现，后续在此登记并挂接功能。
/// </summary>
public static class FracturedMaskTool
{
    public static ToolDefinition Definition { get; } = new(
        Name: "Fractured Mask",
        IsBlue: true,
        Level1Effect: "原版效果（未修饰）",
        Level2Effect: "待实现",
        Level3Effect: "待实现");
}
