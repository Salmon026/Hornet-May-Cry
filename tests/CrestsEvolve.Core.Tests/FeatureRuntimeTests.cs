using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Tools;
using CrestsEvolve.Features;
using CrestsEvolve.GameInterop;
using CrestsEvolve.UI;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class FeatureRuntimeTests
{
    private sealed class FakePresenter : IUiPresenter
    {
        public List<UiProjection> Projections { get; } = new();
        public void Present(UiProjection projection) => Projections.Add(projection);
        public void Hide() { }
    }

    private sealed class FakeGameApi : IGameApi
    {
        public string CurrentCrestId { get; set; } = "hunter";
        public int CurrentSilk => 0;
        public int CurrentHealth => 1;
        public int MaxHealth => 5;
        public bool TryHeal(int amount, string reason) => true;
        public bool TrySpendSilk(int amount, string reason) => true;
        public void AddSilk(int amount, string reason) { }
        public void AddShards(int amount, string reason) { }
        public void AddBlueHealth(int amount, string reason) { }
        public void SetBlueHealth(int amount, string reason) { }
        public void ClearBlueHealth(string reason) { }
        public void RefreshBlueHealthHud(int? targetCount, string reason) { }
        public void SetTemporaryCharmLevelOffset(int offset, string source) { }
        public void SetTemporaryMaxHealth(int? maxHealth) { }
        public IDisposable AcquireInvulnerability(string source, double maxDurationSeconds) => new Noop();
        public bool TryInvokeVanillaAction(string bindingId) => true;
        public void SpawnAdditionalDamage(AdditionalDamageCommand command) { }
    public bool SpawnPlayerExplosion(double damage, string sourceTag, float radius) => true;
    public bool SpawnPlayerExplosionAt(double damage, string sourceTag, float radius, UnityEngine.Vector3 position) => true;
        public bool TryGetToolColor(string toolId, out ToolColorKind color)
        {
            color = ToolColorKind.Skill;
            return false;
        }
        public void Dispose() { }

        private sealed class Noop : IDisposable
        {
            public void Dispose() { }
        }
    }

    private static (GameEventHub Events, FeatureRuntime Runtime, FakePresenter Presenter, FakeGameApi Game) Create()
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var game = new FakeGameApi();
        var presenter = new FakePresenter();
        var runtime = new FeatureRuntime(log, events, game, presenter);
        runtime.Start();
        return (events, runtime, presenter, game);
    }

    [Fact]
    public void BenchRested_EmitsProjection()
    {
        var (events, runtime, presenter, _) = Create();
        var before = presenter.Projections.Count;

        events.PublishBenchRested();

        Assert.True(presenter.Projections.Count > before);
        runtime.Dispose();
    }

    [Fact]
    public void PlayerDamageAfter_EmitsProjection()
    {
        var (events, runtime, presenter, _) = Create();
        var before = presenter.Projections.Count;

        events.PublishAfter(new PlayerDamageEvent(1, "hazard.spikes"));

        Assert.True(presenter.Projections.Count > before);
        runtime.Dispose();
    }

    [Fact]
    public void PlayerDied_EmitsProjection()
    {
        var (events, runtime, presenter, _) = Create();
        var before = presenter.Projections.Count;

        events.PublishPlayerDied();

        Assert.True(presenter.Projections.Count > before);
        runtime.Dispose();
    }

    [Fact]
    public void SceneChanged_EmitsProjection()
    {
        var (events, runtime, presenter, _) = Create();
        var before = presenter.Projections.Count;

        events.PublishSceneChanged("Fungus3_17");

        Assert.True(presenter.Projections.Count > before);
        runtime.Dispose();
    }

    [Fact]
    public void CrestChanged_UpdatesProjectionCrestId()
    {
        var (events, runtime, presenter, _) = Create();

        events.Publish(new CrestChangedEvent("hunter", "reaper"));

        Assert.Equal("reaper", presenter.Projections[^1].CrestId);
        runtime.Dispose();
    }

    [Fact]
    public void Presenter_ReceivesProjections_WithIncrementingRevision()
    {
        var (events, runtime, presenter, _) = Create();

        events.PublishBenchRested();
        events.Publish(new CrestChangedEvent("hunter", "reaper"));

        Assert.True(presenter.Projections.Count >= 3);
        var revisions = presenter.Projections.Select(p => p.Revision).ToArray();
        Assert.Equal(revisions, revisions.OrderBy(x => x));
        Assert.True(revisions.Distinct().Count() == revisions.Length);
        runtime.Dispose();
    }
}
