using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Health;

namespace CrestsEvolve.Features.Tools.Blue;

/// <summary>
/// 记忆晶石白槽：Bind 治疗完成且实际回血时生成 1 个冰像。
/// 门控：白槽佩戴 + RevengeWhiteOnHeal + HealSourceKind.Bind + Applied > 0。
/// </summary>
public sealed class RevengeCrystalWhiteSlotDriver : IDisposable
{
    public const string ToolName = "Revenge Crystal";

    private readonly ManualLogSource _log;
    private readonly GameEventHub _events;
    private readonly Func<string, HealSourceKind> _classify;
    private readonly Func<string, bool> _isEquippedInWhiteSlot;
    private readonly Func<string, ToolEffectSpec> _effectsFor;
    private readonly Action<int> _spawn;
    private bool _started;
    private bool _warned;

    public RevengeCrystalWhiteSlotDriver(
        ManualLogSource log,
        GameEventHub events,
        Func<string, HealSourceKind> classify,
        Func<string, bool> isEquippedInWhiteSlot,
        Func<string, ToolEffectSpec> effectsFor,
        Action<int> spawn)
    {
        _log = log ?? throw new ArgumentNullException(nameof(log));
        _events = events ?? throw new ArgumentNullException(nameof(events));
        _classify = classify ?? throw new ArgumentNullException(nameof(classify));
        _isEquippedInWhiteSlot = isEquippedInWhiteSlot ?? throw new ArgumentNullException(nameof(isEquippedInWhiteSlot));
        _effectsFor = effectsFor ?? throw new ArgumentNullException(nameof(effectsFor));
        _spawn = spawn ?? throw new ArgumentNullException(nameof(spawn));
    }

    public void Start()
    {
        if (_started) return;
        _started = true;
        _events.HealResolved += OnHealResolved;
    }

    public void Dispose()
    {
        _started = false;
        _events.HealResolved -= OnHealResolved;
    }

    private void OnHealResolved(HealEvent e)
    {
        if (!_started) return;
        try
        {
            var inWhiteSlot = _isEquippedInWhiteSlot(ToolName);
            var effectEnabled = _effectsFor(ToolName).RevengeWhiteOnHeal;
            var kind = _classify(e.SourceTag);
            // 白槽按“完整 Bind 动作”触发：满血时 Applied=0 也算一次 Bind；多重缚丝每段各触发一次。
            var trigger = e.Requested > 0 && inWhiteSlot && effectEnabled && kind == HealSourceKind.Bind;
            if (!trigger) return;
            _spawn(1);
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
    }

    private void WarnOnce(Exception ex)
    {
        if (_warned) return;
        _warned = true;
        _log.LogWarning($"[RevengeCrystalWhiteSlot] trigger failed: {ex.Message}");
    }
}
