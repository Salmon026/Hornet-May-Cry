using System;
using GlobalSettings;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// SHA-020/021：萨满普通亡怒期间——
/// 剑气（Source 名含 Wave/Rune，U 启发式）命中像平A一样回丝（默认 1，若同时在平A范围内自然叠加）；
/// 剑气/蓄力斩（Source 名含 Charge Slash）可暴击（基础 10%）。
/// 暴击只置 CriticalHit，由原版按 WandererCritMultiplier 结算。
/// </summary>
public static class ShamanRageDamagePatch
{
    /// <summary>可注入的随机数（0..1），默认 UnityEngine.Random，测试时可替换。</summary>
    public static Func<float> NextFloat { get; set; } = () => UnityEngine.Random.Range(0f, 1f);

    public static void Prefix(ref HitInstance hitInstance)
    {
        if (!ShamanRageBridge.IsActive()) return;
        if (!hitInstance.IsHeroDamage) return;

        var sourceName = hitInstance.Source != null ? hitInstance.Source.name : string.Empty;
        var isWave = IsWaveHit(sourceName);
        var isChargeSlash = sourceName.IndexOf("Charge Slash", StringComparison.OrdinalIgnoreCase) >= 0;

        if (isWave)
        {
            var silk = ShamanRageBridge.WaveSilkPerHit();
            if (silk > 0)
            {
                var hero = HeroController.instance;
                if (hero != null)
                {
                    hero.AddSilk(silk, false, SilkSpool.SilkAddSource.Normal);
                }
            }
        }

        if ((isWave || isChargeSlash) && !hitInstance.CriticalHit)
        {
            var chance = ShamanRageBridge.CritChance();
            if (chance > 0.0 && NextFloat() <= (float)chance)
            {
                hitInstance.CriticalHit = true;
            }
        }
    }

    private static bool IsWaveHit(string sourceName)
    {
        // U 启发式：剑气=蓄力斩释放的波（Rune Rage 波）；探针拿到 E1 对象名后替换。
        return sourceName.IndexOf("Wave", StringComparison.OrdinalIgnoreCase) >= 0
            || sourceName.IndexOf("Rune", StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
