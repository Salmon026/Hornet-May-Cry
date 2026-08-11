using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Balance;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Rage;
using CrestsEvolve.Core.State;
using CrestsEvolve.Core.Tools;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Passives;
using CrestsEvolve.Features.Rage;
using CrestsEvolve.Features.Tools;
using CrestsEvolve.GameInterop;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class HunterToolLevelProjectionTests
{
    private sealed class RecordingGameApi : IGameApi
    {
        public List<(int Offset, string Source)> Offsets { get; } = new();

        public string CurrentCrestId => "hunter";
        public int CurrentSilk => 0;
        public int CurrentHealth { get; set; } = 1;
        public int MaxHealth { get; set; } = 5;
        public bool TryHeal(int amount, string reason) => true;
        public bool TrySpendSilk(int amount, string reason) => true;
        public void AddSilk(int amount, string reason) { }
        public void AddShards(int amount, string reason) { }
        public void AddBlueHealth(int amount, string reason) { }
        public void SetBlueHealth(int amount, string reason) { }
        public void ClearBlueHealth(string reason) { }
        public void RefreshBlueHealthHud(int? targetCount, string reason) { }
        public void SetTemporaryCharmLevelOffset(int offset, string source) => Offsets.Add((offset, source));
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

    private static AttackEvent Attack(AttackKind kind = AttackKind.Normal, int hitIndex = 0) =>
        new(1, 2, 3, kind, "test." + kind, 10, hitIndex, false);

    private static (
        HunterToolLevelProjection Projection,
        GameEventHub Events,
        RecordingGameApi Game,
        FakeClock Clock,
        StatusIconLedger Ledger,
        HunterPassive Hunter,
        PassiveGate Gate,
        ToolLevelService ToolLevels) Create(bool enabled = true)
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var clock = new FakeClock();
        var game = new RecordingGameApi();
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition("hunter.conqueror", "hunter", 12));
        var gate = new PassiveGate("hunter", PassiveCrestIds.Hunter);
        gate.Update("hunter", true);
        var hunter = new HunterPassive(true, events, ledger, clock, gate);
        hunter.Start("hunter");
        PassiveEffects.SetPassivesActive(true);
        var toolLevels = new ToolLevelService();
        var balance = HunterBalanceOptions.Defaults with { Enabled = enabled };
        var projection = new HunterToolLevelProjection(log, game, hunter, toolLevels, balance);
        projection.Start();
        return (projection, events, game, clock, ledger, hunter, gate, toolLevels);
    }

    [Fact]
    public void TwelveNormalAttacks_GrantToolOffsetOne()
    {
        var (projection, events, game, _, ledger, _, _, toolLevels) = Create(enabled: true);

        for (var i = 0; i < 12; i++) events.Publish(Attack());

        Assert.Equal(1, toolLevels.GetOffset(HunterToolLevelProjection.ToolOffsetSource));
        Assert.DoesNotContain(game.Offsets, o => o.Source == "HUN-002" || o.Source == "HUN-003");
        Assert.Equal(12, ledger.Snapshot().Icons.Single(i => i.Key == "hunter.conqueror").Current);
        projection.Dispose();
    }

    [Fact]
    public void NonNormalAttacks_DoNotStack()
    {
        var (projection, events, _, _, ledger, _, _, _) = Create(enabled: true);

        events.Publish(Attack(AttackKind.Skill));
        events.Publish(Attack(AttackKind.Charge));
        events.Publish(Attack(AttackKind.Dash));

        Assert.Equal(0, ledger.Snapshot().Icons.Single(i => i.Key == "hunter.conqueror").Current);
        projection.Dispose();
    }

    [Fact]
    public void BelowTwelve_NoToolOffset()
    {
        var (projection, events, _, _, _, _, _, toolLevels) = Create(enabled: true);
        for (var i = 0; i < 6; i++) events.Publish(Attack());

        Assert.Equal(0, toolLevels.GetOffset(HunterToolLevelProjection.ToolOffsetSource));
        projection.Dispose();
    }

    [Fact]
    public void GateClosed_ClearsComboAndOffsets()
    {
        var (projection, events, game, _, ledger, _, gate, toolLevels) = Create(enabled: true);
        for (var i = 0; i < 12; i++) events.Publish(Attack());
        Assert.Equal(1, toolLevels.GetOffset(HunterToolLevelProjection.ToolOffsetSource));

        gate.Update("hunter", false);

        Assert.Equal(0, toolLevels.GetOffset(HunterToolLevelProjection.ToolOffsetSource));
        Assert.Contains(game.Offsets, o => o.Offset == 0 && o.Source == "hunter-gate-closed");
        Assert.Equal(0, ledger.Snapshot().Icons.Single(i => i.Key == "hunter.conqueror").Current);
        projection.Dispose();
    }

    [Fact]
    public void Damage_DoesNotReduceCombo()
    {
        var (projection, events, _, _, ledger, _, _, _) = Create(enabled: true);
        for (var i = 0; i < 6; i++) events.Publish(Attack());

        events.PublishAfter(new PlayerDamageEvent(1, "hazard.spikes"));

        Assert.Equal(6, ledger.Snapshot().Icons.Single(i => i.Key == "hunter.conqueror").Current);
        projection.Dispose();
    }

    [Fact]
    public void HealAndBenchAndScene_DoNotClearCombo()
    {
        var (projection, events, _, _, ledger, _, _, _) = Create(enabled: true);
        for (var i = 0; i < 6; i++) events.Publish(Attack());

        events.PublishResolved(new HealEvent(1, 1, "test.heal"));
        events.PublishBenchRested();
        events.PublishSceneChanged("test_scene");

        Assert.Equal(6, ledger.Snapshot().Icons.Single(i => i.Key == "hunter.conqueror").Current);
        projection.Dispose();
    }

    [Fact]
    public void Death_ClearsComboAndToolOffset()
    {
        var (projection, events, _, _, ledger, _, _, toolLevels) = Create(enabled: true);
        for (var i = 0; i < 12; i++) events.Publish(Attack());

        events.PublishPlayerDied();

        Assert.Equal(0, ledger.Snapshot().Icons.Single(i => i.Key == "hunter.conqueror").Current);
        Assert.Equal(0, toolLevels.GetOffset(HunterToolLevelProjection.ToolOffsetSource));
        projection.Dispose();
    }

    [Fact]
    public void Tick_DecaysAfterFiveSecondsIdle()
    {
        var (projection, events, _, clock, ledger, hunter, _, _) = Create(enabled: true);
        for (var i = 0; i < 6; i++) events.Publish(Attack());

        clock.Advance(5.1);
        hunter.Tick(0);

        Assert.Equal(5, ledger.Snapshot().Icons.Single(i => i.Key == "hunter.conqueror").Current);
        projection.Dispose();
    }

    [Fact]
    public void Rage_KeepsMinStacksAndCharmProjection()
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var clock = new FakeClock();
        var game = new RecordingGameApi();
        var ledger = new StatusIconLedger();
        ledger.Register(new StatusIconDefinition("hunter.conqueror", "hunter", 12));
        var gate = new PassiveGate("hunter", PassiveCrestIds.Hunter);
        gate.Update("hunter", true);
        var hunter = new HunterPassive(true, events, ledger, clock, gate);
        hunter.Start("hunter");
        PassiveEffects.SetPassivesActive(true);

        var behaviors = new RageBehaviorRegistry();
        behaviors.Register(new DefaultRageBehavior(RageBalanceOptions.Defaults));
        behaviors.Register(new HunterRageBehavior(HunterBalanceOptions.Defaults));
        var rage = new RageFeature(
            log,
            events,
            game,
            behaviors,
            RageBalanceOptions.Defaults,
            currentStacks: () => hunter.Combo.LayerCount,
            isEnhancing: () => false);
        rage.Start();

        var toolLevels = new ToolLevelService();
        var projection = new HunterToolLevelProjection(
            log, game, hunter, toolLevels, HunterBalanceOptions.Defaults, rage);
        projection.Start();

        Assert.Equal(RageMode.Rage, rage.CurrentMode);
        Assert.Equal(6, hunter.Combo.LayerCount);
        Assert.Contains(game.Offsets, o => o.Offset == 1 && o.Source == "HUN-021");

        game.CurrentHealth = 5;
        events.PublishBenchRested();

        Assert.Equal(RageMode.None, rage.CurrentMode);
        Assert.Contains(game.Offsets, o => o.Offset == 0 && o.Source == "hunter-rage-exit");
        projection.Dispose();
        rage.Dispose();
    }
}
