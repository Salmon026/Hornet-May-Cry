using BepInEx.Logging;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.State;
using CrestsEvolve.Core.Tools;
using CrestsEvolve.Features;
using CrestsEvolve.GameInterop;
using CrestsEvolve.UI;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class FeatureRuntimeTests
{
    private sealed class FakeModule : ICrestModule
    {
        public FakeModule(string crestId) => CrestId = crestId;

        public string CrestId { get; }
        public List<ResetReason> Resets { get; } = new();
        public bool IsActive { get; private set; }

        public void Activate() => IsActive = true;
        public void Deactivate() => IsActive = false;
        public void Reset(ResetReason reason) => Resets.Add(reason);
        public void Tick() { }
        public void Dispose() { }
    }

    private sealed class FakePresenter : IUiPresenter
    {
        public List<UiProjection> Projections { get; } = new();
        public void Present(UiProjection projection) => Projections.Add(projection);
        public void Hide() { }
    }

    private sealed class FakeGameApi : IGameApi
    {
        public string CurrentCrestId => "hunter";
        public int CurrentSilk => 0;
        public bool TrySpendSilk(int amount, string reason) => true;
        public void AddSilk(int amount, string reason) { }
        public void SetTemporaryCharmLevelOffset(int offset, string source) { }
        public IDisposable AcquireInvulnerability(string source, double maxDurationSeconds) => new Noop();
        public bool TryInvokeVanillaAction(string bindingId) => true;
        public void SpawnAdditionalDamage(AdditionalDamageCommand command) { }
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

    private static (GameEventHub Events, FeatureRuntime Runtime, FakeModule Hunter, FakeModule Reaper, FakePresenter Presenter) Create()
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var registry = new CrestModuleRegistry();
        var hunter = new FakeModule("hunter");
        var reaper = new FakeModule("reaper");
        registry.Register(hunter);
        registry.Register(reaper);
        var presenter = new FakePresenter();
        var runtime = new FeatureRuntime(log, events, registry, new FakeGameApi(), presenter);
        runtime.Start();
        return (events, runtime, hunter, reaper, presenter);
    }

    [Fact]
    public void BenchRested_ResetsActiveModule()
    {
        var (events, runtime, hunter, _, _) = Create();

        events.PublishBenchRested();

        Assert.Contains(ResetReason.BenchRested, hunter.Resets);
        runtime.Dispose();
    }

    [Fact]
    public void PlayerDamageAfter_ResetsWithDamaged()
    {
        var (events, runtime, hunter, _, _) = Create();

        events.PublishAfter(new PlayerDamageEvent(1, "hazard.spikes"));

        Assert.Contains(ResetReason.Damaged, hunter.Resets);
        runtime.Dispose();
    }

    [Fact]
    public void PlayerDied_ResetsWithDied()
    {
        var (events, runtime, hunter, _, _) = Create();

        events.PublishPlayerDied();

        Assert.Contains(ResetReason.Died, hunter.Resets);
        runtime.Dispose();
    }

    [Fact]
    public void SceneChanged_ResetsWithSceneChanged()
    {
        var (events, runtime, hunter, _, _) = Create();

        events.PublishSceneChanged("Fungus3_17");

        Assert.Contains(ResetReason.SceneChanged, hunter.Resets);
        runtime.Dispose();
    }

    [Fact]
    public void CrestChanged_ResetsOld_ActivatesNew()
    {
        var (events, runtime, hunter, reaper, _) = Create();

        events.Publish(new CrestChangedEvent("hunter", "reaper"));

        Assert.Contains(ResetReason.CrestSwitch, hunter.Resets);
        Assert.True(reaper.IsActive);
        Assert.False(hunter.IsActive);
        runtime.Dispose();
    }

    [Fact]
    public void Presenter_ReceivesProjections_WithIncrementingRevision()
    {
        var (events, runtime, _, _, presenter) = Create();

        events.PublishBenchRested();
        events.Publish(new CrestChangedEvent("hunter", "reaper"));

        Assert.True(presenter.Projections.Count >= 3);
        var revisions = presenter.Projections.Select(p => p.Revision).ToArray();
        Assert.Equal(revisions, revisions.OrderBy(x => x));
        Assert.True(revisions.Distinct().Count() == revisions.Length);
        Assert.Equal("reaper", presenter.Projections[^1].CrestId);
        runtime.Dispose();
    }
}
