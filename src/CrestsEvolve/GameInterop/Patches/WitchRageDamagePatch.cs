using System;
using GlobalEnums;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// WIT-021/022/023：女巫普通亡怒期间的命中旁路——
/// 锯齿环（Brolly Spike）可暴击（置 CriticalHit，由原版按 WandererCritMultiplier 结算）；
/// 缚丝回血技能（Source 名含 Bind）伤害 ×1.5；下劈（Down + Slash/Spike）伤害 ×1.5。
/// 锯齿环/下劈对象识别为 U 启发式，待探针确认 E1 路径后替换。
/// </summary>
public static class WitchRageDamagePatch
{
    public const double DownslashDamageMultiplier = 1.5; // WIT-023

    /// <summary>可注入的随机数（0..1），默认 UnityEngine.Random，测试时可替换。</summary>
    public static Func<float> NextFloat { get; set; } = () => UnityEngine.Random.Range(0f, 1f);

    public static void Prefix(ref HitInstance hitInstance)
    {
        if (!WitchRageBridge.IsActive()) return;
        if (!hitInstance.IsHeroDamage) return;

        var sourceName = hitInstance.Source != null ? hitInstance.Source.name : string.Empty;

        // WIT-022：缚丝回血技能命中伤害 ×1.5（范围缩放由 WitchBindRangeScaler 负责）。
        if (sourceName.IndexOf("Bind", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            var bindMultiplier = WitchRageBridge.BindDamageMultiplier();
            if (bindMultiplier > 1.0)
            {
                hitInstance.DamageDealt = (int)Math.Round(hitInstance.DamageDealt * bindMultiplier);
            }
        }

        // WIT-023：下劈 ×1.5（沿用余震/不灭之握的启发式）。
        if (hitInstance.AttackType == AttackTypes.Nail || hitInstance.AttackType == AttackTypes.Generic)
        {
            if (sourceName.IndexOf("Down", StringComparison.OrdinalIgnoreCase) >= 0
                && (sourceName.IndexOf("Slash", StringComparison.OrdinalIgnoreCase) >= 0
                    || sourceName.IndexOf("Spike", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                hitInstance.DamageDealt = (int)Math.Round(hitInstance.DamageDealt * DownslashDamageMultiplier);
            }
        }

        // WIT-021：锯齿环可暴击。原版 HealthManager.Hit 在 CriticalHit=true 时按
        // Gameplay.WandererCritMultiplier（默认 ×3）结算并播放暴击特效，因此这里只置标志。
        if (!hitInstance.CriticalHit && IsSawbladeHit(hitInstance))
        {
            var chance = WitchRageBridge.SawbladeCritChance();
            if (chance > 0.0 && NextFloat() <= (float)chance)
            {
                hitInstance.CriticalHit = true;
            }
        }
    }

    private static bool IsSawbladeHit(HitInstance hit)
    {
        var toolId = WitchRageBridge.SawbladeToolId();
        if (!string.IsNullOrWhiteSpace(toolId)
            && hit.RepresentingTool != null
            && string.Equals(hit.RepresentingTool.name, toolId, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var sourceName = hit.Source != null ? hit.Source.name : string.Empty;
        return sourceName.IndexOf("Brolly", StringComparison.OrdinalIgnoreCase) >= 0
            || sourceName.IndexOf("Saw", StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
