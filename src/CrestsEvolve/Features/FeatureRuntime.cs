using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.State;
using CrestsEvolve.GameInterop;
using CrestsEvolve.UI;

namespace CrestsEvolve.Features;

public sealed class FeatureRuntime : IDisposable
{
    private readonly ManualLogSource _log;
    private readonly GameEventHub _events;
    private readonly CrestModuleRegistry _registry;
    private readonly IGameApi _game;
    private readonly IUiPresenter _presenter;
    private long _projectionRevision;

    public FeatureRuntime(
        ManualLogSource log,
        GameEventHub events,
        CrestModuleRegistry registry,
        IGameApi game,
        IUiPresenter presenter)
    {
        _log = log; _events = events; _registry = registry; _game = game; _presenter = presenter;
    }

    public void Start()
    {
        _events.CrestChanged += OnCrestChanged;
        _events.BenchRested += OnBenchRested;
        _events.PlayerDamageAfter += OnPlayerDamaged;
        _events.PlayerDied += OnPlayerDied;
        _events.SceneChanged += OnSceneChanged;
        _registry.Activate(_game.CurrentCrestId);
        PresentActive();
    }

    private void OnCrestChanged(CrestChangedEvent e)
    {
        _registry.Active?.Reset(ResetReason.CrestSwitch);
        _registry.Activate(e.Current);
        PresentActive();
    }

    private void OnBenchRested() => DispatchReset(ResetReason.BenchRested);
    private void OnPlayerDamaged(PlayerDamageEvent e) => DispatchReset(ResetReason.Damaged);
    private void OnPlayerDied() => DispatchReset(ResetReason.Died);
    private void OnSceneChanged(string scene) => DispatchReset(ResetReason.SceneChanged);

    private void DispatchReset(ResetReason reason)
    {
        _registry.Active?.Reset(reason);
        PresentActive();
    }

    private void PresentActive()
    {
        var active = _registry.Active;
        _presenter.Present(new UiProjection(
            CrestId: active?.CrestId ?? "none",
            EnhancementStacks: 0,
            RemainingSeconds: 0,
            NormalAttackDamage: 0,
            MarkedHealth: 0,
            MarkedHealthKind: "",
            Rage: false,
            SuperRage: false,
            SpecialMode: false,
            CharmLevelOffset: 0,
            SilkShieldRemaining: 0,
            RageRemainingSeconds: 0,
            Revision: ++_projectionRevision));
    }

    public void Dispose()
    {
        _events.CrestChanged -= OnCrestChanged;
        _events.BenchRested -= OnBenchRested;
        _events.PlayerDamageAfter -= OnPlayerDamaged;
        _events.PlayerDied -= OnPlayerDied;
        _events.SceneChanged -= OnSceneChanged;
        _registry.Dispose();
    }
}
