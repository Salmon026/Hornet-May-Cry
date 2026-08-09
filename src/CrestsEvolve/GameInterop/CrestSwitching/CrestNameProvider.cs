using System;
using System.Linq;
using BepInEx.Configuration;
using CrestsEvolve.GameInterop.Input;
using GlobalSettings;

namespace CrestsEvolve.GameInterop.CrestSwitching;

/// <summary>
/// 原版/自定义纹章名称映射（从原 CrestQuickSwitchIntegration 拆出）。
/// 只负责把方向键输入解析成目标纹章名，不执行切换。
/// </summary>
public sealed class CrestNameProvider
{
    private readonly ConfigEntry<string> _queenCrestId;

    public CrestNameProvider(ConfigEntry<string> queenCrestId) => _queenCrestId = queenCrestId;

    public string? Toolmaster => SafeCrestName(() => Gameplay.ToolmasterCrest);
    public string Queen => _queenCrestId.Value;
    public string? Spell => SafeCrestName(() => Gameplay.SpellCrest);
    public string? Hunter => GetBestHunterName();
    public string? Reaper => SafeCrestName(() => Gameplay.ReaperCrest);
    public string? Warrior => SafeCrestName(() => Gameplay.WarriorCrest);
    public string? Wanderer => SafeCrestName(() => Gameplay.WandererCrest);
    public string? Witch => SafeCrestName(() => Gameplay.WitchCrest);

    public string[] AllCrestNames() =>
        new[]
        {
            Toolmaster,
            Queen,
            Spell,
            Hunter,
            Reaper,
            Warrior,
            Wanderer,
            Witch,
        }
        .Where(x => !string.IsNullOrWhiteSpace(x))
        .Distinct(StringComparer.Ordinal)
        .ToArray()!;

    public string? ResolveDirectionTarget(string current, int directionMask, bool isLong) =>
        directionMask switch
        {
            DirectionMasks.Up => ToggleLogic(current, isLong, Toolmaster, Queen),
            DirectionMasks.Down => ToggleLogic(current, isLong, Spell, Hunter),
            DirectionMasks.Left => ToggleLogic(current, isLong, Reaper, Warrior),
            DirectionMasks.Right => ToggleLogic(current, isLong, Wanderer, Witch),
            _ => null,
        };

    private static string? ToggleLogic(
        string current,
        bool isLong,
        string? primary,
        string? secondary)
    {
        if (string.IsNullOrWhiteSpace(primary) || string.IsNullOrWhiteSpace(secondary)) return null;
        return isLong
            ? current == secondary ? primary : secondary
            : current == primary ? secondary : primary;
    }

    private static string? SafeCrestName(Func<ToolCrest> getter)
    {
        try { return getter()?.name; }
        catch { /* crest may not exist until later game state */ return null; }
    }

    private string? GetBestHunterName()
    {
        try
        {
            if (Gameplay.HunterCrest3 != null && Gameplay.HunterCrest3.IsUnlocked)
                return Gameplay.HunterCrest3.name;
        }
        catch { /* hunter crest 3 may be locked */ }

        try
        {
            if (Gameplay.HunterCrest2 != null && Gameplay.HunterCrest2.IsUnlocked)
                return Gameplay.HunterCrest2.name;
        }
        catch { /* hunter crest 2 may be locked */ }

        return SafeCrestName(() => Gameplay.HunterCrest);
    }
}
