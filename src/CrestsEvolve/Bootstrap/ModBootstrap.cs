using System;
using CrestsEvolve.Core.Balance;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Buffs;
using CrestsEvolve.Core.Charms;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Infrastructure;
using CrestsEvolve.Core.Random;
using CrestsEvolve.Core.Time;
using CrestsEvolve.Core.Tools;
using CrestsEvolve.Features;
using CrestsEvolve.Features.CrestSwitching;
using CrestsEvolve.GameInterop;
using CrestsEvolve.GameInterop.Binding;
using CrestsEvolve.UI;

namespace CrestsEvolve.Bootstrap;

public sealed class ModBootstrap : IDisposable
{
    private readonly ManualLogSource _log;
    private readonly ConfigFile _config;
    private readonly Harmony _harmony;
    private FeatureRuntime? _runtime;
    private IGameApi? _game;
    private CrestQuickSwitchIntegration? _crestQuickSwitch;
    private GameEventPatches? _eventPatches;
    private ToolUpgradeFeature? _toolUpgradeFeature;

    public ModBootstrap(ManualLogSource log, ConfigFile config, Harmony harmony)
    {
        _log = log;
        _config = config;
        _harmony = harmony;
    }

    public void Start()
    {
        var enabled = _config.Bind("General", "Enabled", true, "Master switch.");
        var traceEvents = _config.Bind("Debug", "TraceEvents", false, "Verbose combat event logging.");
        if (!enabled.Value)
        {
            _log.LogInfo("CrestsEvolve is disabled by configuration.");
            return;
        }

        var container = new ServiceContainer();
        var events = new GameEventHub(_log, traceEvents.Value);
        var clock = new UnityClock();
        var bindings = GameBindingConfig.LoadOrCreate(_log);
        var resolver = new DynamicPatchResolver(_log, bindings);
        var game = new ReflectionGameApi(_log, events, resolver);
        var presenter = new LogUiPresenter(_log);
        var needleforge = new NeedleforgeAdapter(_log);
        var balance = BalanceBinder.Bind(_config, _log);
        var pipeline = new DamagePipeline();
        var random = new UnityRandom();
        var leaseService = new InvulnerabilityLeaseService(clock);
        var toolUpgradeService = new ToolUpgradeService(balance.Tools.Upgrades, balance.Safety.MaxDamageMultiplier);
        var shieldState = new SilkShieldStateService();
        var negotiation = new DamageNegotiationService();
        negotiation.Register(new InvulnerabilityNegotiator(
            "invulnerability",
            100,
            () => leaseService.IsInvulnerable));
        negotiation.Register(new SilkShieldNegotiator(
            "silk-shield",
            50,
            new SilkShieldPolicy(),
            () => shieldState.IsActive, // MOT 模块在未来填充阶段调用 SetActive
            () => game.CurrentSilk,
            () => (int)balance.SilkMother.SilkPerMaskDamage));
        var charmRegistry = new CharmEnhancementRegistry();

        container.Register(_log);
        container.Register(_config);
        container.Register(_harmony);
        container.Register(balance);
        container.Register(pipeline);
        container.Register<IRandom>(random);
        container.Register(leaseService);
        container.Register(toolUpgradeService);
        container.Register(shieldState);
        container.Register(negotiation);
        container.Register(charmRegistry);
        container.Register<ITemporaryCharmLevelProjection>(new InMemoryCharmLevelProjection());
        container.Register(events);
        container.Register<IClock>(clock);
        container.Register(bindings);
        container.Register(resolver);
        container.Register<IGameApi>(game);
        container.Register(presenter);
        container.Register(needleforge);

        needleforge.Initialize();
        _game = game;

        var registry = CrestModuleFactory.CreateDefaultRegistry(container);
        _runtime = new FeatureRuntime(_log, events, registry, game, presenter);
        _runtime.Start();

        _eventPatches = new GameEventPatches(_log, events, resolver, _harmony, negotiation, game);
        _eventPatches.Install();

        _toolUpgradeFeature = new ToolUpgradeFeature(
            _log, events, game, toolUpgradeService, balance.Tools.Upgrades);
        _toolUpgradeFeature.Start();

        _crestQuickSwitch = CrestQuickSwitchIntegration.Install(_log, _config, _harmony);

        // Actual patch classes should be applied only after resolver diagnostics pass.
        resolver.WriteReport();
        _log.LogInfo("CrestsEvolve architecture runtime started.");
    }

    public void Dispose()
    {
        _toolUpgradeFeature?.Dispose();
        _crestQuickSwitch?.Dispose();
        _eventPatches?.Dispose();
        _runtime?.Dispose();
        _game?.Dispose();
    }
}
