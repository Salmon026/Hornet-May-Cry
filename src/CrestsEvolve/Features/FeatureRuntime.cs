using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Health;
using CrestsEvolve.Core.Rage;
using CrestsEvolve.Core.State;
using CrestsEvolve.GameInterop;
using CrestsEvolve.Features.Rage;
using CrestsEvolve.UI;

namespace CrestsEvolve.Features;

public sealed class FeatureRuntime : IDisposable
{
    private readonly ManualLogSource _log;
    private readonly GameEventHub _events;
    private readonly IGameApi _game;
    private readonly IUiPresenter _presenter;
    private readonly MarkedHealthService? _markedHealth;
    private readonly RageFeature? _rage;
    private RageSnapshot? _rageSnapshot;
    private string _currentCrestId = "";
    private long _projectionRevision;

    public FeatureRuntime(
        ManualLogSource log,
        GameEventHub events,
        IGameApi game,
        IUiPresenter presenter,
        MarkedHealthService? markedHealth = null,
        RageFeature? rage = null)
    {
        _log = log; _events = events; _game = game; _presenter = presenter;
        _markedHealth = markedHealth;
        _rage = rage;
    }

    public void Start()
    {
        _events.CrestChanged += OnCrestChanged;
        _events.BenchRested += OnBenchRested;
        _events.PlayerDamageAfter += OnPlayerDamaged;
        _events.PlayerDied += OnPlayerDied;
        _events.SceneChanged += OnSceneChanged;
        if (_rage != null) _rage.Changed += OnRageChanged;
        _currentCrestId = _game.CurrentCrestId ?? "";
        PresentActive();
    }

    public void RefreshProjection() => PresentActive();

    private void OnCrestChanged(CrestChangedEvent e)
    {
        _currentCrestId = e.Current;
        PresentActive();
    }
    private void OnBenchRested() => PresentActive();
    private void OnPlayerDamaged(PlayerDamageEvent e) => PresentActive();
    private void OnPlayerDied() => PresentActive();
    private void OnSceneChanged(string scene) => PresentActive();

    private void PresentActive()
    {
        var snap = _markedHealth?.Snapshot;
        _presenter.Present(new UiProjection(
            CrestId: _currentCrestId,
            EnhancementStacks: 0,
            RemainingSeconds: 0,
            NormalAttackDamage: 0,
            RedMarkedHealth: snap?.Red ?? 0,
            GreenMarkedHealth: snap?.Green ?? 0,
            PurpleMarkedHealth: snap?.Purple ?? 0,
            BlueMarkedHealth: snap?.Blue ?? 0,
            RedOverflow: snap?.RedOverflow ?? 0,
            GreenOverflow: snap?.GreenOverflow ?? 0,
            Rage: _rageSnapshot?.Mode != null && _rageSnapshot.Mode != RageMode.None,
            SuperRage: _rageSnapshot?.Mode == RageMode.SuperRage,
            SpecialMode: false,
            CharmLevelOffset: 0,
            SilkShieldRemaining: 0,
            RageRemainingSeconds: _rageSnapshot?.RemainingSeconds ?? 0,
            Revision: ++_projectionRevision));
    }

    private void OnRageChanged(RageSnapshot snapshot)
    {
        _rageSnapshot = snapshot;
        PresentActive();
    }

    public void Dispose()
    {
        _events.CrestChanged -= OnCrestChanged;
        _events.BenchRested -= OnBenchRested;
        _events.PlayerDamageAfter -= OnPlayerDamaged;
        _events.PlayerDied -= OnPlayerDied;
        _events.SceneChanged -= OnSceneChanged;
        if (_rage != null) _rage.Changed -= OnRageChanged;
    }
}
