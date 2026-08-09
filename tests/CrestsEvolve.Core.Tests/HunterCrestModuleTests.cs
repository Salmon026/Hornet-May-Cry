using BepInEx.Logging;
using CrestsEvolve.Core.Balance;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.State;
using CrestsEvolve.Core.Tools;
using CrestsEvolve.Features.Crests;
using CrestsEvolve.GameInterop;
using Xunit;

namespace CrestsEvolve.Core.Tests;

public sealed class HunterCrestModuleTests
{
    private sealed class RecordingGameApi : IGameApi
    {
        public List<(int Offset, string Source)> Offsets { get; } = new();

        public string CurrentCrestId => "hunter";
        public int CurrentSilk => 0;
        public bool TrySpendSilk(int amount, string reason) => true;
        public void AddSilk(int amount, string reason) { }
        public void SetTemporaryCharmLevelOffset(int offset, string source) => Offsets.Add((offset, source));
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

    private static AttackEvent Attack(int hitIndex = 0) =>
        new(1, 2, 3, AttackKind.Normal, "test.normal", 10, hitIndex, false);

    private static (HunterCrestModule Module, GameEventHub Events, RecordingGameApi Game, FakeClock Clock) Create(
        bool enabled = true)
    {
        var log = new ManualLogSource("test");
        var events = new GameEventHub(log, trace: false);
        var clock = new FakeClock();
        var game = new RecordingGameApi();
        var balance = HunterBalanceOptions.Defaults with { Enabled = enabled };
        var module = new HunterCrestModule(log, events, clock, game, balance);
        return (module, events, game, clock);
    }

    [Fact]
    public void Enabled_PublishingAttacks_RaisesLevel2AndLevel3CharmOffsets()
    {
        var (module, events, game, _) = Create(enabled: true);
        module.Activate();

        for (var i = 0; i < 12; i++) events.Publish(Attack());

        Assert.Contains(game.Offsets, o => o.Offset == 1 && o.Source == "HUN-002");
        Assert.Contains(game.Offsets, o => o.Offset == 2 && o.Source == "HUN-003");
        module.Dispose();
    }

    [Fact]
    public void Disabled_DoesNotSubscribeToAttacks()
    {
        var (module, events, game, _) = Create(enabled: false);
        module.Activate();

        for (var i = 0; i < 12; i++) events.Publish(Attack());

        Assert.Empty(game.Offsets);
        module.Dispose();
    }

    [Fact]
    public void ResetDamaged_DoesNotResetCombo()
    {
        var (module, events, game, _) = Create(enabled: true);
        module.Activate();
        for (var i = 0; i < 6; i++) events.Publish(Attack());
        var offsetCountAfterCombo = game.Offsets.Count;

        module.Reset(ResetReason.Damaged);

        Assert.Equal(offsetCountAfterCombo, game.Offsets.Count);
        Assert.Contains(game.Offsets, o => o.Offset == 1 && o.Source == "HUN-002");
        module.Dispose();
    }

    [Fact]
    public void ResetBenchRested_ClearsComboAndOffset()
    {
        var (module, events, game, _) = Create(enabled: true);
        module.Activate();
        for (var i = 0; i < 6; i++) events.Publish(Attack());

        module.Reset(ResetReason.BenchRested);

        Assert.Contains(game.Offsets, o => o.Offset == 0);
        module.Dispose();
    }
}
