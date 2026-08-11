using BepInEx.Configuration;
using BepInEx.Logging;
using System;

namespace CrestsEvolve.Features.StatusIcons;

/// <summary>收割者强攻（REA-060）：强化前 4 秒丝球掉率窗口 + 自动收集。</summary>
public sealed record ReaperStrongOptions(
    bool Enabled,
    double DropRateWindowSeconds,
    double StackDurationSeconds,
    double SilkDropP1,
    double SilkDropP2,
    double SilkDropP3,
    bool AutoCollectEnabled);

/// <summary>收割者丛刃（新效果）：10 秒正计时，满后攻速 +30%，3 次普攻清空。</summary>
public sealed record ReaperSubBladeOptions(
    bool Enabled,
    double CycleSeconds,
    double AttackSpeedBonus,
    int ChargedAttackCount);

/// <summary>火刀（承接原丛刃效果）：挥刀窗口叠层、加伤、燃爆、火刀视觉。</summary>
public sealed record ReaperFireBladeOptions(
    bool Enabled,
    double WindowStart,
    double WindowEnd,
    double PreciseStart,
    double PreciseEnd,
    double FireBuffBonus,
    double ExplosionRadius,
    double ExplosionDamageMultiplier,
    double ParryExplosionDamage,
    bool FireVisualEnabled);

public sealed record ReaperOptions(
    ReaperStrongOptions Strong,
    ReaperSubBladeOptions SubBlade,
    ReaperFireBladeOptions FireBlade);

public static class ReaperBinder
{
    public static ReaperOptions Bind(ConfigFile config, ManualLogSource log)
    {
        var strongEnabled = config.Bind("Reaper.StrongAttack", "Enabled", true, "Enable the Reaper strong-attack icon and drop-rate window (REA-060).").Value;
        var dropWindow = config.Bind("Reaper.StrongAttack", "DropRateWindowSeconds", 4.0, "How many seconds at the start of Reaper enhancement use the modified silk drop rates.").Value;
        var stackDuration = config.Bind("Reaper.StrongAttack", "StackDurationSeconds", 7.0, "Seconds added to the Reaper enhancement duration each time bind completes while enhanced.").Value;
        var dropText = config.Bind("Reaper.StrongAttack", "SilkDropProbabilities", "0.15,0.50,0.35", "Silk bundle drop probabilities (1/2/3 orbs) during the drop-rate window.").Value;
        var autoCollect = config.Bind("Reaper.StrongAttack", "AutoCollectEnabled", true, "Auto-collect Reaper silk bundles on natural expiry or bind completion while enhanced.").Value;
        var (p1, p2, p3) = ParseDropProbabilities(dropText, log);

        var subEnabled = config.Bind("Reaper.SubBlade", "Enabled", true, "Enable the Reaper sub-blade passive (10s cycle + attack speed).").Value;
        var subCycle = config.Bind("Reaper.SubBlade", "CycleSeconds", 10.0, "Seconds until the sub-blade charges (attack speed bonus becomes available).").Value;
        var subAttackSpeed = config.Bind("Reaper.SubBlade", "AttackSpeedBonus", 0.30, "Attack-speed bonus while charged (timings divided by 1 + bonus).").Value;
        var subCharges = config.Bind("Reaper.SubBlade", "ChargedAttackCount", 3, "Normal attacks consumed before the sub-blade charge clears.").Value;

        var fireEnabled = config.Bind("Reaper.FireBlade", "Enabled", true, "Enable the Fire Blade passive (Flintslate second form; window stacking, damage, explosions).").Value;
        var windowStart = config.Bind("Reaper.FireBlade", "WindowStart", 0.20, "Fire-blade press window start after a nail swing.").Value;
        var windowEnd = config.Bind("Reaper.FireBlade", "WindowEnd", 0.30, "Fire-blade press window end after a nail swing.").Value;
        var preciseStart = config.Bind("Reaper.FireBlade", "PreciseStart", 0.27, "Precise fire-blade window start; grants +3 layers.").Value;
        var preciseEnd = config.Bind("Reaper.FireBlade", "PreciseEnd", 0.30, "Precise fire-blade window end; grants +3 layers.").Value;
        var fireBuffBonus = config.Bind("Reaper.FireBlade", "FireBuffBonus", 0.25, "Vanilla fire-buff damage bonus assumed by the passive (damage x (1 + 2 x bonus), [待实测]).").Value;
        var fireRadius = config.Bind("Reaper.FireBlade", "ExplosionRadius", 3.0, "Fire-blade explosion radius in meters (REA-006/007, [待实测]).").Value;
        var fireMultiplier = config.Bind("Reaper.FireBlade", "ExplosionDamageMultiplier", 3.0, "Fire-blade explosion damage over the triggering attack's base damage (REA-006/007, [待实测]).").Value;
        var parryDamage = config.Bind("Reaper.FireBlade", "ParryExplosionDamage", 10.0, "Fire-blade explosion damage when triggered by parry (no base attack damage, [待实测]).").Value;
        var fireVisual = config.Bind("Reaper.FireBlade", "FireVisualEnabled", true, "Apply vanilla fire-nail visual (HeroNailImbuement.SetElement) while layers > 0.").Value;

        var strong = new ReaperStrongOptions(
            strongEnabled,
            Math.Max(0.0, dropWindow),
            Math.Max(0.0, stackDuration),
            p1,
            p2,
            p3,
            autoCollect);
        var subBlade = new ReaperSubBladeOptions(
            subEnabled,
            Math.Max(0.1, subCycle),
            Math.Max(0.0, subAttackSpeed),
            Math.Max(1, subCharges));
        var fireBlade = new ReaperFireBladeOptions(
            fireEnabled,
            Math.Max(0.0, windowStart),
            Math.Max(windowStart, windowEnd),
            Math.Max(windowStart, preciseStart),
            Math.Max(preciseStart, preciseEnd),
            Math.Max(0.0, fireBuffBonus),
            Math.Max(0.1, fireRadius),
            Math.Max(0.0, fireMultiplier),
            Math.Max(0.0, parryDamage),
            fireVisual);
        log.LogDebug($"[Reaper] config bound: strong={strong}, subBlade={subBlade}, fireBlade={fireBlade}");
        return new ReaperOptions(strong, subBlade, fireBlade);
    }

    private static (double P1, double P2, double P3) ParseDropProbabilities(
        string text,
        ManualLogSource log)
    {
        var parts = text.Split(',');
        for (var i = 0; i < parts.Length; i++) parts[i] = parts[i].Trim();
        if (parts.Length == 3
            && double.TryParse(parts[0], out var p1)
            && double.TryParse(parts[1], out var p2)
            && double.TryParse(parts[2], out var p3))
        {
            return (p1, p2, p3);
        }
        log.LogWarning($"[Reaper] invalid SilkDropProbabilities '{text}'; using 0.15,0.50,0.35.");
        return (0.15, 0.50, 0.35);
    }
}
