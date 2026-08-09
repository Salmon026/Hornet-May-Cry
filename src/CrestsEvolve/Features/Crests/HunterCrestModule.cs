using BepInEx.Logging;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Balance;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.State;
using CrestsEvolve.Core.Time;
using CrestsEvolve.GameInterop;

namespace CrestsEvolve.Features.Crests;

public sealed class HunterCrestModule : ICrestModule
{
    private readonly ManualLogSource _log;
    private readonly GameEventHub _events;
    private readonly IGameApi _game;
    private readonly HunterBalanceOptions _balance;
    private readonly TimedStackCounter _combo;
    private bool _active;

    public HunterCrestModule(
        ManualLogSource log,
        GameEventHub events,
        IClock clock,
        IGameApi game,
        HunterBalanceOptions balance)
    {
        _log = log; _events = events; _game = game; _balance = balance;
        _combo = new TimedStackCounter(balance.Level3Threshold, balance.StackDurationSeconds, clock);
        _combo.ThresholdReached += (_, e) =>
        {
            if (!_active) return;
            if (e.Threshold == _balance.Level2Threshold)
                _game.SetTemporaryCharmLevelOffset(_balance.Level2CharmOffset, "HUN-002");
            if (e.Threshold == _balance.Level3Threshold)
                _game.SetTemporaryCharmLevelOffset(_balance.Level3CharmOffset, "HUN-003");
        };
        _combo.Expired += (_, _) => ResetCombo();
    }

    public string CrestId => "hunter";

    public void Activate()
    {
        if (_active) return;
        _active = true;
        if (!_balance.Enabled)
        {
            _log.LogDebug("Hunter module disabled by balance config (Hunter.Enabled=false).");
            return;
        }

        _events.AttackResolved += OnAttack;
        _log.LogDebug("Hunter module activated.");
    }

    public void Deactivate()
    {
        if (!_active) return;
        _active = false;
        _events.AttackResolved -= OnAttack;
        ResetCombo();
        _game.SetTemporaryCharmLevelOffset(0, "hunter-deactivate");
    }

    public void Reset(ResetReason reason)
    {
        // HUN-001: 受伤不打断连击；其余生命周期原因都清空连击。
        if (reason == ResetReason.Damaged) return;
        ResetCombo();
    }

    public void Tick()
    {
        if (_balance.Enabled) _combo.Tick();
    }
    public void Dispose() => Deactivate();

    private void OnAttack(AttackEvent e)
    {
        if (e.IsAdditionalDamage) return;
        _combo.Add(1, refreshDuration: true, thresholds: new[] { _balance.Level2Threshold, _balance.Level3Threshold });
        // HUN-005 should be applied through an attack-shape modifier and an invulnerability lease,
        // not by permanently changing the vanilla dash attack prefab.
    }

    private void ResetCombo()
    {
        _combo.Clear();
        _game.SetTemporaryCharmLevelOffset(0, "hunter-reset");
    }
}
