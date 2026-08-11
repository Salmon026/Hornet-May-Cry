using System;
using System.Collections.Generic;

namespace CrestsEvolve.Features.Tools;

/// <summary>
/// 工具 -> 专属纹章：佩戴对应纹章时圆环变白并触发专属效果。
/// 骰子默认绑定漫游者（白色 = 暴击模式），可用配置修改。
/// </summary>
public sealed class ToolExclusiveCrests
{
    private readonly Dictionary<string, string> _map = new(StringComparer.Ordinal);

    public ToolExclusiveCrests(string diceCrestId)
    {
        _map["Magnetite Dice"] = diceCrestId;
    }

    public void Bind(string toolName, string crestId) => _map[toolName] = crestId;

    public bool IsExclusiveActive(string toolName, string currentCrestId) =>
        _map.TryGetValue(toolName, out var crestId) &&
        string.Equals(crestId, currentCrestId, StringComparison.OrdinalIgnoreCase);
}
