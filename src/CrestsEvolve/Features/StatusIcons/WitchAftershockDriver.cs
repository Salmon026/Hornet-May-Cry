using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Health;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Passives;

namespace CrestsEvolve.Features.StatusIcons;

/// <summary>
/// 女巫余震：缚丝治疗每 1 格血 +1 层（上限 10）；被攻击 -2 层；
/// 层数 >0 时下劈/冲刺伤害 ×1.5（补丁）；图标只在层数 >0 时显示。
/// </summary>
public sealed class WitchAftershockDriver : IDisposable
{
    public const string IconKey = "witch.aftershock";
    public const string IconOwner = "witch-aftershock";

    private const int MaxLayers = 10;

    private readonly ManualLogSource _log;
    private readonly GameEventHub _events;
    private readonly StatusIconLedger _ledger;
    private readonly PassiveGate _gate;
    private readonly Func<string, HealSourceKind> _classify;
    private int _layers;
    private bool _started;
    private bool _active;

    public WitchAftershockDriver(
        ManualLogSource log,
        GameEventHub events,
        StatusIconLedger ledger,
        Func<string, HealSourceKind> classify,
        PassiveGate gate)
    {
        _log = log;
        _events = events;
        _ledger = ledger;
        _classify = classify;
        _gate = gate ?? throw new ArgumentNullException(nameof(gate));
        _gate.ActiveChanged += OnGateChanged;
    }

    public int Layers => _layers;

    /// <summary>门控引用（测试与外部桥接读取）。</summary>
    public PassiveGate Gate => _gate;

    public void Start(string currentCrestId)
    {
        if (_started) return;
        _started = true;
        _events.HealResolved += OnHealResolved;
        _events.PlayerDamageAfter += OnPlayerDamage;
        _events.BenchRested += OnLifecycleReset;
        _events.PlayerDied += OnLifecycleReset;
        _events.SceneChanged += OnSceneChanged;
        Apply();
        OnGateChanged(_gate.IsActive);
    }

    public void Dispose()
    {
        _started = false;
        _events.HealResolved -= OnHealResolved;
        _events.PlayerDamageAfter -= OnPlayerDamage;
        _events.BenchRested -= OnLifecycleReset;
        _events.PlayerDied -= OnLifecycleReset;
        _events.SceneChanged -= OnSceneChanged;
        _gate.ActiveChanged -= OnGateChanged;
        _layers = 0;
        Apply();
    }

    private void OnHealResolved(HealEvent e)
    {
        if (!_started || !_active) return;
        if (_classify(e.SourceTag) != HealSourceKind.Bind) return;
        var healed = e.Applied > 0 ? e.Applied : e.Requested;
        if (healed <= 0) return;
        AddLayers(healed);
    }

    private void OnPlayerDamage(PlayerDamageEvent e)
    {
        if (!_started || !_active) return;
        if (e.Cancelled || _layers <= 0) return;
        ConsumeLayers(2);
    }

    private void OnGateChanged(bool active)
    {
        _active = active;
        if (!active) Reset("gate closed");
    }

    private void OnSceneChanged(string scene) => OnLifecycleReset();

    private void OnLifecycleReset() => Reset("lifecycle reset");

    private void AddLayers(int amount)
    {
        _layers = Math.Min(MaxLayers, _layers + amount);
        Apply();
        _log.LogDebug($"[WitchAftershock] +{amount} layer(s) ({_layers}/{MaxLayers}).");
    }

    private void ConsumeLayers(int amount)
    {
        _layers = Math.Max(0, _layers - amount);
        Apply();
        _log.LogDebug($"[WitchAftershock] damaged: -{amount} layer(s) ({_layers} left).");
    }

    private void Reset(string reason)
    {
        if (_layers == 0) return;
        _layers = 0;
        Apply();
        _log.LogDebug($"[WitchAftershock] reset ({reason}).");
    }

    private void Apply()
    {
        _ledger.Set(IconKey, IconOwner, _layers);
        _ledger.SetVisible(IconKey, IconOwner, _layers > 0);
    }
}
