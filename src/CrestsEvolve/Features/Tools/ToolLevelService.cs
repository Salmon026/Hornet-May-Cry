using System;
using System.Collections.Generic;

namespace CrestsEvolve.Features.Tools;

/// <summary>
/// 工具等级（1~3）：1 = 原版（L1），2/3 对应原版没有的 2/3 级效果，HUD 图标显示 2/3、3/3。
/// 基础等级永远为 1；临时等级偏移（国王之魂/虚空之心/编织者之歌/蜂巢之血/猎手满层）在其上叠加。
/// </summary>
public sealed class ToolLevelService
{
    private readonly Dictionary<string, int> _levels = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _offsets = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Dictionary<string, int>> _toolOffsets = new(StringComparer.Ordinal);

    public event Action<string, int>? LevelChanged;

    /// <summary>任何等级/偏移实际变化后触发，供 HUD 驱动订阅刷新。</summary>
    public event Action? Changed;

    public int GetLevel(string toolName) =>
        _levels.TryGetValue(toolName, out var level) ? level : 1;

    /// <summary>全部临时等级偏移之和（如国王之魂/编织者之歌、猎手 12 层），只影响运行时显示，不写存档。</summary>
    public int TemporaryOffset
    {
        get
        {
            var total = 0;
            foreach (var offset in _offsets.Values) total += offset;
            foreach (var sourceOffsets in _toolOffsets.Values)
            {
                foreach (var offset in sourceOffsets.Values) total += offset;
            }
            return total;
        }
    }

    public int GetOffset(string source)
    {
        if (string.IsNullOrWhiteSpace(source)) throw new ArgumentException("Offset source is required.", nameof(source));
        return _offsets.TryGetValue(source, out var offset) ? offset : 0;
    }

    /// <summary>按来源设置临时等级偏移（可多个来源叠加，0~3 钳制）。</summary>
    public void SetOffset(string source, int offset)
    {
        if (string.IsNullOrWhiteSpace(source)) throw new ArgumentException("Offset source is required.", nameof(source));
        var clamped = Math.Clamp(offset, 0, 3);
        if (_offsets.TryGetValue(source, out var current) && current == clamped) return;
        _offsets[source] = clamped;
        Changed?.Invoke();
    }

    public void ClearOffset(string source)
    {
        if (string.IsNullOrWhiteSpace(source)) throw new ArgumentException("Offset source is required.", nameof(source));
        if (_offsets.Remove(source)) Changed?.Invoke();
    }

    /// <summary>按工具设置临时等级偏移（如国王之魂只影响蓝工具、编织者之歌只影响黄工具）。</summary>
    public void SetOffsetForTool(string source, string toolName, int offset)
    {
        if (string.IsNullOrWhiteSpace(source)) throw new ArgumentException("Offset source is required.", nameof(source));
        if (string.IsNullOrWhiteSpace(toolName)) throw new ArgumentException("Tool name is required.", nameof(toolName));
        if (!_toolOffsets.TryGetValue(source, out var toolOffsets))
        {
            toolOffsets = new Dictionary<string, int>(StringComparer.Ordinal);
            _toolOffsets[source] = toolOffsets;
        }
        var clamped = Math.Clamp(offset, 0, 3);
        if (toolOffsets.TryGetValue(toolName, out var current) && current == clamped) return;
        toolOffsets[toolName] = clamped;
        Changed?.Invoke();
    }

    public void ClearOffsetForTool(string source, string toolName)
    {
        if (string.IsNullOrWhiteSpace(source) || string.IsNullOrWhiteSpace(toolName)) return;
        if (_toolOffsets.TryGetValue(source, out var toolOffsets))
        {
            if (!toolOffsets.Remove(toolName)) return;
            if (toolOffsets.Count == 0) _toolOffsets.Remove(source);
            Changed?.Invoke();
        }
    }

    public void ClearToolOffsets(string source)
    {
        if (string.IsNullOrWhiteSpace(source)) return;
        if (_toolOffsets.Remove(source)) Changed?.Invoke();
    }

    public int EffectiveLevel(string toolName) =>
        Math.Clamp(GetLevel(toolName) + TotalOffsetFor(toolName), 1, 3);

    public void SetLevel(string toolName, int level)
    {
        var clamped = Math.Clamp(level, 1, 3);
        if (_levels.TryGetValue(toolName, out var current) && current == clamped) return;
        _levels[toolName] = clamped;
        LevelChanged?.Invoke(toolName, clamped);
        Changed?.Invoke();
    }

    /// <summary>清除全部显式等级（恢复基础 1），返回被清除的工具数。</summary>
    public int ResetLevels()
    {
        if (_levels.Count == 0) return 0;
        var count = _levels.Count;
        _levels.Clear();
        Changed?.Invoke();
        return count;
    }

    private int TotalOffsetFor(string toolName)
    {
        var total = 0;
        foreach (var offset in _offsets.Values) total += offset;
        foreach (var sourceOffsets in _toolOffsets.Values)
        {
            if (sourceOffsets.TryGetValue(toolName, out var offset)) total += offset;
        }
        return total;
    }
}
