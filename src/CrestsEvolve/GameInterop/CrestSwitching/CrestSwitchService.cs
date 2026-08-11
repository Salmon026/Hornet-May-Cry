using System;
using BepInEx.Configuration;
using BepInEx.Logging;
using UnityEngine;

namespace CrestsEvolve.GameInterop.CrestSwitching;

/// <summary>
/// 换纹章事务唯一所有者（CREST_SWITCH_SAFETY.md）：
/// 只有这里调用 ResetAllCrestState / SetEquippedCrest / SendEquippedChangedEvent。
/// 冲刺来源切换会做前置归一化与切换后恢复窗口。
/// </summary>
public sealed class CrestSwitchService
{
    private readonly ManualLogSource _log;
    private readonly HeroReflectionCache _heroReflection;
    private readonly ConfigEntry<float> _invulnerabilitySeconds;
    private readonly ConfigEntry<bool> _replenishAllCrestsAtBench;
    private readonly ConfigEntry<string> _queenCrestId;
    private readonly ConfigEntry<int> _postSwapRecoveryFrames;

    public CrestSwitchService(
        ManualLogSource log,
        HeroReflectionCache heroReflection,
        ConfigEntry<float> invulnerabilitySeconds,
        ConfigEntry<bool> replenishAllCrestsAtBench,
        ConfigEntry<string> queenCrestId,
        ConfigEntry<int> postSwapRecoveryFrames)
    {
        _log = log;
        _heroReflection = heroReflection;
        _invulnerabilitySeconds = invulnerabilitySeconds;
        _replenishAllCrestsAtBench = replenishAllCrestsAtBench;
        _queenCrestId = queenCrestId;
        _postSwapRecoveryFrames = postSwapRecoveryFrames;
    }

    public bool IsApplyingSwap { get; private set; }
    public bool IsReplenishLooping { get; private set; }
    public bool PostSwapWasFromDash { get; private set; }
    public int PostSwapRecoveryUntilFrame { get; private set; } = -1;

    public bool IsSafeToSwapNow(HeroController hero)
    {
        if (hero == null || hero.playerData == null) return false;
        if (_heroReflection.IsDashLikeActive(hero)) return false;
        if (_heroReflection.IsAttackOrChargeActive(hero)) return false;
        if (!_heroReflection.HasControl(hero)) return false;
        return true;
    }

    public bool TryApply(string targetName, string reason, bool fromDash, HeroController hero)
    {
        if (IsApplyingSwap || hero?.playerData == null) return false;
        IsApplyingSwap = true;

        try
        {
            ToolCrest target = ToolItemManager.GetCrestByName(targetName);
            if (target == null)
            {
                _log.LogWarning($"Crest quick switch target not found: {targetName}");
                return false;
            }

            int silkBefore = hero.playerData.silk;

            if (fromDash)
            {
                // 关键修复：不要只清 cState.dashing。冲刺状态结束后 Rigidbody2D 的 X 速度
                // 仍可能残留，ResetAllCrestState/换纹章会让负责收尾的原动作逻辑失去机会。
                _heroReflection.NormalizeDashExit(hero, zeroHorizontalVelocity: true);
            }

            ToolEquipsSnapshot.Log(_log, $"switch-before:{reason}:{target.name}");
            _heroReflection.ApplyInvincibility(hero, Math.Max(0f, _invulnerabilitySeconds.Value));

            hero.ResetAllCrestState();
            ToolItemManager.SetEquippedCrest(target.name);
            ToolItemManager.SendEquippedChangedEvent(true);
            ToolEquipsSnapshot.Log(_log, $"switch-after:{reason}:{target.name}");
            hero.playerData.silk = silkBefore;

            if (fromDash)
            {
                PostSwapWasFromDash = true;
                PostSwapRecoveryUntilFrame = Time.frameCount + Math.Max(1, _postSwapRecoveryFrames.Value);
                _heroReflection.NormalizeDashExit(hero, zeroHorizontalVelocity: true);
            }

            _log.LogInfo($"Crest switched -> {target.name} [{reason}]");
            return true;
        }
        catch (Exception ex)
        {
            _log.LogError($"Crest switch failed: target={targetName}, reason={reason}, error={ex}");
            return false;
        }
        finally
        {
            IsApplyingSwap = false;
        }
    }

    public void EndPostSwapRecovery()
    {
        PostSwapWasFromDash = false;
        PostSwapRecoveryUntilFrame = -1;
    }

    public bool TryReplenishAllCrestsAtBench(
        ref bool doReplenish,
        ToolItemManager.ReplenishMethod method,
        HeroController hero,
        CrestNameProvider names)
    {
        if (!_replenishAllCrestsAtBench.Value) return true;
        if (hero?.playerData == null) return true;
        if (method.ToString().IndexOf("Bench", StringComparison.OrdinalIgnoreCase) < 0) return true;
        if (IsReplenishLooping) return true;

        string originalCrest = hero.playerData.CurrentCrestID;
        string[] crestNames = names.AllCrestNames();

        try
        {
            IsReplenishLooping = true;

            foreach (string crestName in crestNames)
            {
                ToolCrest crest = ToolItemManager.GetCrestByName(crestName);
                if (crest == null || !crest.IsUnlocked || crest.IsHidden) continue;

                hero.ResetAllCrestState();
                ToolItemManager.SetEquippedCrest(crest.name);
                ToolItemManager.TryReplenishTools(true, method);
            }
        }
        catch (Exception ex)
        {
            _log.LogError($"Replenish-all-crests-at-bench failed: {ex}");
        }
        finally
        {
            try
            {
                hero.ResetAllCrestState();
                ToolItemManager.SetEquippedCrest(originalCrest);
                ToolItemManager.SendEquippedChangedEvent(true);
            }
            catch (Exception restoreEx)
            {
                _log.LogError($"Failed to restore crest after bench replenishment: {restoreEx}");
            }

            IsReplenishLooping = false;
        }

        return true;
    }
}
