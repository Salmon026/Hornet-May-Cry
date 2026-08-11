using System;
using System.Reflection;
using BepInEx.Logging;
using CrestsEvolve.Core.Balance;
using CrestsEvolve.Core.Health;
using CrestsEvolve.GameInterop.Binding;
using UnityEngine;

namespace CrestsEvolve.GameInterop;

/// <summary>
/// 标记血与游戏之间的桥：生质液瓶佩戴、野兽强化状态、治疗来源分类窗口。
/// 所有候选 Key 均来自 config/game-bindings.json 或配置，状态 U/E3，未验证项只探针不硬绑。
/// </summary>
public sealed class MarkedHealthBridge
{
    private readonly ManualLogSource _log;
    private readonly HealthBalanceOptions _options;
    private readonly FieldInfo? _rageHealTimeLeftField;
    private double _bindWindowEnd;
    private double _chargedWindowEnd;
    private bool _toolProbeLogged;
    private bool _fieldProbeLogged;

    public MarkedHealthBridge(ManualLogSource log, DynamicPatchResolver resolver, HealthBalanceOptions options)
    {
        _log = log ?? throw new ArgumentNullException(nameof(log));
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _rageHealTimeLeftField = resolver?.ResolveField("player.beast.heal-time-left");
    }

    public bool IsLifebloodSyringeEquipped()
    {
        try
        {
            var equipped = ToolItemManager.IsToolEquipped(_options.LifebloodSyringeToolId);
            if (!_toolProbeLogged)
            {
                _toolProbeLogged = true;
                _log.LogInfo(
                    $"[MarkedHealth][probe] lifebloodSyringeToolId='{_options.LifebloodSyringeToolId}' " +
                    $"equipped={equipped} (E3 candidate; verify via GetAllTools)");
            }
            return equipped;
        }
        catch (Exception ex)
        {
            if (!_toolProbeLogged)
            {
                _toolProbeLogged = true;
                _log.LogWarning(
                    $"[MarkedHealth] IsToolEquipped failed for '{_options.LifebloodSyringeToolId}': {ex.Message}");
            }
            return false;
        }
    }

    public bool IsBeastEnhancementActive()
    {
        try
        {
            var hero = HeroController.instance;
            return hero != null && hero.WarriorState.RageEffectTimeLeft > 0f;
        }
        catch
        {
            return false;
        }
    }

    public bool IsBeastHealQuotaExhausted()
    {
        if (_rageHealTimeLeftField == null) return false;
        try
        {
            var hero = HeroController.instance;
            if (hero == null) return false;
            var value = (float)_rageHealTimeLeftField.GetValue(hero.WarriorState);
            if (!_fieldProbeLogged)
            {
                _fieldProbeLogged = true;
                _log.LogInfo(
                    $"[MarkedHealth][probe] WarriorState.RageHealTimeLeft={value} " +
                    "(U candidate; semantics pending HEALTH-001)");
            }
            return value <= 0f;
        }
        catch (Exception ex)
        {
            if (!_fieldProbeLogged)
            {
                _fieldProbeLogged = true;
                _log.LogWarning($"[MarkedHealth] RageHealTimeLeft read failed: {ex.Message}");
            }
            return false;
        }
    }

    public HealSourceKind Classify(string sourceTag)
    {
        var hero = HeroController.instance;
        if (hero != null && hero.cState != null && (hero.cState.focusing || hero.cState.isBinding))
        {
            return HealSourceKind.Bind;
        }
        var now = Time.unscaledTimeAsDouble;
        if (_bindWindowEnd > now) return HealSourceKind.Bind;
        if (_chargedWindowEnd > now) return HealSourceKind.ChargedAttack;
        if (Contains(sourceTag, "bind")) return HealSourceKind.Bind;
        if (Contains(sourceTag, "charge")) return HealSourceKind.ChargedAttack;
        return HealSourceKind.Unknown;
    }

    public void OpenBindHealWindow(double seconds)
    {
        if (seconds <= 0) return;
        _bindWindowEnd = Math.Max(_bindWindowEnd, Time.unscaledTimeAsDouble + seconds);
        _log.LogDebug($"[MarkedHealth] bind heal classification window opened ({seconds}s).");
    }

    public void OpenChargedHealWindow(double seconds)
    {
        if (seconds <= 0) return;
        _chargedWindowEnd = Math.Max(_chargedWindowEnd, Time.unscaledTimeAsDouble + seconds);
        _log.LogDebug($"[MarkedHealth] charged heal classification window opened ({seconds}s).");
    }

    public void NotifyBindCompleted()
    {
        _log.LogInfo("[MarkedHealth][probe] BindCompleted fired; opening bind heal window (E3 candidate).");
        OpenBindHealWindow(1.0);
    }

    private static bool Contains(string? value, string keyword) =>
        value != null && value.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0;
}
