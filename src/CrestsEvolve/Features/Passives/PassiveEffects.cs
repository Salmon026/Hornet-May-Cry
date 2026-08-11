using System;
using System.Collections.Generic;
using BepInEx.Logging;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Health;
using CrestsEvolve.Core.State;
using CrestsEvolve.Core.Time;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.StatusIcons;

namespace CrestsEvolve.Features.Passives;

/// <summary>
/// 被动效果管理器：每个被动一个文件（含丝母），统一 Start/Tick/Dispose 与门控刷新；
/// 主开关关闭 = 回到原版。
/// </summary>
public sealed class PassiveEffects : IDisposable
{
    /// <summary>
    /// 全局被动门控：只有佩戴 Ionia 等被动工具时才为 true。
    /// </summary>
    public static bool PassivesActive { get; private set; }

    public static void SetPassivesActive(bool value) => PassivesActive = value;

    private readonly bool _enabled;
    private readonly ManualLogSource _log;
    private readonly GameEventHub _events;
    private readonly Func<bool> _isPassiveToolEquipped;
    private readonly List<IPassiveEffect> _effects = new();
    private string _currentCrestId = "";

    public PassiveEffects(
        PassiveEffectOptions options,
        ManualLogSource log,
        GameEventHub events,
        StatusIconLedger ledger,
        IClock clock,
        StatusIconOptions iconOptions,
        WandererPassiveOptions wandererOptions,
        WandererEnhancementState wandererEnhancement,
        ReaperOptions reaperOptions,
        ArchitectOptions architectOptions,
        Func<string> currentCrestId,
        Func<bool> isReaperModeActive,
        Func<float> reaperSecondsLeft,
        Func<double, bool> spawnElectrocuteExplosion,
        Func<double, bool> spawnSubBladeExplosion,
        Action? applyFireVisual,
        Action<float> addBeastDuration,
        Action<double> beastPredatorChargeHit,
        Func<string, HealSourceKind> classifyHeal,
        Action<double> witchGraspHit,
        Action swiftTrigger,
        Func<bool> isDashSprintActive,
        Action acquireDashInvulnerability,
        Action<int> addShards,
        Action spawnSpiritFlame,
        Action grantShamanBrew,
        Func<bool> isPassiveToolEquipped,
        Func<float> beastRemainingSeconds,
        Action<int> addSilk,
        Func<int, bool> trySpendSilk,
        Func<int> currentSilk,
        Action<int> setTemporaryCharmOffset,
        Action<float>? addReaperDuration = null,
        Action? clearReaperDuration = null)
    {
        _enabled = options.Enabled;
        _log = log;
        _events = events;
        _isPassiveToolEquipped = isPassiveToolEquipped;

        Hunter = new HunterPassive(
            options.Hunter, events, ledger, clock,
            new PassiveGate("hunter", PassiveCrestIds.Hunter, options.Hunter));
        _effects.Add(Hunter);
        Wanderer = new WandererPassive(
            options.Wanderer && wandererOptions.Enabled, log, events, ledger, clock,
            wandererEnhancement, wandererOptions,
            new PassiveGate("wanderer", PassiveCrestIds.Wanderer, options.Wanderer && wandererOptions.Enabled));
        if (!_enabled) return;

        _effects.Add(Wanderer);
        Reaper = new ReaperPassive(
            options.Reaper, log, events, ledger, clock, reaperOptions,
            isReaperModeActive, reaperSecondsLeft, currentCrestId,
            spawnSubBladeExplosion, applyFireVisual,
            new PassiveGate("reaper", PassiveCrestIds.Reaper, options.Reaper),
            addReaperDuration,
            clearReaperDuration);
        _effects.Add(Reaper);
        Beast = new BeastPassive(
            options.Beast, log, events, ledger, clock, beastRemainingSeconds,
            addBeastDuration, beastPredatorChargeHit,
            new PassiveGate("beast", PassiveCrestIds.Beast, options.Beast),
            99,
            iconOptions.GetIcon("beast.predator").Max);
        _effects.Add(Beast);
        Witch = new WitchPassive(
            options.Witch, log, events, ledger, clock, classifyHeal, witchGraspHit,
            swiftTrigger, addSilk, isDashSprintActive, acquireDashInvulnerability,
            new PassiveGate("witch", PassiveCrestIds.Witch, options.Witch),
            iconOptions.GetIcon("witch.cycle").Max,
            iconOptions.GetIcon("witch.swift").Max);
        _effects.Add(Witch);
        Architect = new ArchitectPassive(
            options.Architect, log, events, ledger, clock, addShards,
            spawnElectrocuteExplosion, architectOptions,
            new PassiveGate("architect", PassiveCrestIds.Architect, options.Architect),
            iconOptions.GetIcon("architect.cycle").Max);
        _effects.Add(Architect);
        Shaman = new ShamanPassive(
            options.Shaman, log, events, ledger, clock, spawnSpiritFlame,
            grantShamanBrew,
            new PassiveGate("shaman", PassiveCrestIds.Shaman, options.Shaman),
            iconOptions.GetIcon("shaman.cycle").Max,
            iconOptions.GetIcon("shaman.phase").Max);
        _effects.Add(Shaman);
        SilkMother = new SilkMotherPassive(
            options.SilkMother, log, events,
            new PassiveGate("silk-mother", PassiveCrestIds.SilkMother, options.SilkMother),
            trySpendSilk, currentSilk, setTemporaryCharmOffset);
        _effects.Add(SilkMother);
    }

    public HunterPassive? Hunter { get; }
    public WandererPassive? Wanderer { get; }
    public ReaperPassive? Reaper { get; }
    public BeastPassive? Beast { get; }
    public WitchPassive? Witch { get; }
    public ArchitectPassive? Architect { get; }
    public ShamanPassive? Shaman { get; }
    public SilkMotherPassive? SilkMother { get; }

    /// <summary>全部被动（含未启用项），供图标映射等消费。</summary>
    public IReadOnlyList<IPassiveEffect> Effects => _effects;

    public void Start(string currentCrestId)
    {
        if (!_enabled) return;
        _events.ToolEquipsChanged += OnToolEquipsChanged;
        _events.CrestChanged += OnCrestChanged;
        _events.SceneChanged += OnSceneChanged;
        _currentCrestId = currentCrestId ?? "";
        RefreshGates();
        foreach (var effect in _effects) effect.Start(_currentCrestId);
    }

    public void Tick(float deltaSeconds)
    {
        if (!_enabled || !PassivesActive) return;
        foreach (var effect in _effects) effect.Tick(deltaSeconds);
    }

    public void Dispose()
    {
        _events.ToolEquipsChanged -= OnToolEquipsChanged;
        _events.CrestChanged -= OnCrestChanged;
        _events.SceneChanged -= OnSceneChanged;
        PassivesActive = false;
        foreach (var effect in _effects) effect.Dispose();
        _effects.Clear();
    }

    private void OnToolEquipsChanged() => RefreshGates();

    private void OnCrestChanged(CrestChangedEvent e)
    {
        _currentCrestId = e.Current;
        RefreshGates();
    }

    private void OnSceneChanged(string scene) => RefreshGates();

    private void RefreshGates()
    {
        PassivesActive = _isPassiveToolEquipped();
        foreach (var effect in _effects)
        {
            effect.Gate.Update(_currentCrestId, PassivesActive);
        }
        _log.LogDebug($"[Passives] gates refreshed: active={PassivesActive}, crest={_currentCrestId}");
    }

    /// <summary>
    /// 由被动自身的门控纹章与图标登记生成“纹章 → 被动图标”映射，
    /// 替代旧的硬编码 <c>StatusIconDefaults.CrestIconKeys</c> 表。
    /// </summary>
    public IReadOnlyDictionary<string, IReadOnlyList<(string Key, string Owner)>> BuildCrestIconTargets()
    {
        var map = new Dictionary<string, List<(string Key, string Owner)>>(StringComparer.OrdinalIgnoreCase);
        foreach (var effect in _effects)
        {
            foreach (var crestId in effect.Gate.CrestIds)
            {
                if (!map.TryGetValue(crestId, out var list))
                {
                    list = new List<(string Key, string Owner)>();
                    map[crestId] = list;
                }
                foreach (var icon in effect.Icons)
                {
                    if (!list.Contains(icon)) list.Add(icon);
                }
            }
        }

        var result = new Dictionary<string, IReadOnlyList<(string Key, string Owner)>>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in map)
        {
            result[pair.Key] = pair.Value.ToArray();
        }
        return result;
    }
}
