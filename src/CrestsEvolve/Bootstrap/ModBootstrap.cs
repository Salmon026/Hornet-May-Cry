using System;
using System.Collections.Generic;
using System.Reflection;
using CrestsEvolve.Core.Balance;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Buffs;
using CrestsEvolve.Core.Charms;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Health;
using CrestsEvolve.Core.Infrastructure;
using CrestsEvolve.Core.Rage;
using CrestsEvolve.Core.Random;
using CrestsEvolve.Core.State;
using CrestsEvolve.Core.Time;
using CrestsEvolve.Core.Tools;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features;
using CrestsEvolve.Features.CrestSwitching;
using CrestsEvolve.Features.Health;
using CrestsEvolve.Features.Passives;
using CrestsEvolve.Features.Rage;
using CrestsEvolve.Features.StatusIcons;
using CrestsEvolve.Features.Tools;
using CrestsEvolve.Features.Tools.Blue;
using CrestsEvolve.GameInterop;
using CrestsEvolve.GameInterop.Binding;
using CrestsEvolve.GameInterop.Input;
using CrestsEvolve.GameInterop.Patches;
using CrestsEvolve.UI;
using GlobalEnums;
using GlobalSettings;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;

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
    private MarkedHealthService? _markedHealth;
    private MarkedHealthBridge? _markedBridge;
    private MarkedHealthFeature? _markedFeature;
    private MethodBase? _blueHealthMarkActiveMethod;
    private MethodBase? _blueHealthCheckPoisonMethod;
    private MethodBase? _setPoisonTintOverrideMethod;
    private MethodBase? _getConstantsValueOnEnterMethod;
    private MethodBase? _addBlueHealthQueuedMethod;
    private MethodBase? _queueLifeBloodStateQuickMethod;
    private MethodBase? _enterLifebloodStateQuickMethod;
    private MethodBase? _hitMaxBlueHealthMethod;
    private MethodBase? _trySetCorrectFacingMethod;
    private StatusIconLedger? _statusLedger;
    private StatusIconProjector? _statusProjector;
    private StatusIconFeature? _statusIcons;
    private WandererEnhancementState? _wandererEnhancement;
    private GameObject? _skillSignalGo;
    private GameObject? _rageInputGo;
    private GameObject? _tickRunnerGo;
    private GameObject? _toolEquipBridgeGo;
    private GameObject? _witchRageGo;
    private StatusIconTickRunner? _tickRunner;
    private GameEventHub? _events;
    private RageFeature? _rage;
    private MethodBase? _reaperPayoutMethod;
    private MethodBase? _hitMethod;
    private MethodBase? _damageEnemiesDoDamageMethod;
    private MethodBase? _slashStartingMethod;
    private MethodBase? _nailParryMethod;
    private MethodBase? _slotTypeGetter;
    private MethodBase? _crestHasSlotMethod;
    private MethodBase? _startSelectionMethod;
    private MethodBase? _endSelectionMethod;
    private MethodBase? _slotSetEquippedMethod;
    private MethodBase? _placeToolMethod;
    private MethodBase? _isSlotInvalidMethod;
    private MethodBase? _refreshToolsMethod;
    private MethodBase? _toolUpdateEquippedDisplayMethod;
    private MethodBase? _inventorySetCurrentCrestMethod;
    private MethodBase? _inventoryGetEquippedForSlotsMethod;
    private MethodBase? _setEquippedCrestMethod;
    private MethodBase? _takeDamageMethod;
    private RevengeCrystalSpawner? _revengeCrystalSpawner;
    private RevengeCrystalWhiteSlotDriver? _revengeWhiteDriver;
    private MethodBase? _downspikeStartMethod;
    private MethodBase? _playMakerStartMethod;
    private MethodBase? _languageGetMethod;
    private MethodBase? _takeSilkMethod;
    private MethodBase? _dashMethod;
    private MethodBase? _toolStorageMethod;
    private MethodBase? _replenishMultGetter;
    private readonly List<MethodBase> _toolUsageGetters = new();
    private readonly List<MethodBase> _blueToolEffectMethods = new();
    private Action<HealEvent>? _maggotHealRepair;
    private Action<EnemyKilledEvent>? _maggotKillRepair;
    private MethodBase? _reportToolUsedMethod;
    private MethodBase? _replenishToolsMethod;
    private WhiteCharmLevelDriver? _whiteCharmLevels;
    private HunterToolLevelProjection? _hunterToolLevelProjection;
    private HunterStateAccessor? _hunterState;
    private ReaperRageDriver? _reaperRageDriver;
    private BeastRageDriver? _beastRageDriver;
    private FracturedMaskHudDriver? _fracturedMask;
    private ReserveBindHudDriver? _reserveBind;
    private MethodBase? _playerTakeHealthMethod;
    private MethodBase? _reserveBindSetter;
    private MethodBase? _bindCompletedMethod;
    private MethodBase? _bindOrbPlayFrameAnimMethod;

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
        var statusIconSnapshotLogging = _config.Bind(
            "Debug",
            "StatusIconSnapshotLogging",
            false,
            "Log full status-icon snapshots on every revision (heavy; keep false).");
        var toolEquipsDiagnostics = _config.Bind(
            "Debug",
            "ToolEquipsDiagnostics",
            false,
            "Log per-crest ToolEquips snapshots around quick switching and inventory crest selection (diagnostic; keep false).");
        ToolEquipsDiagnostics.Enabled = toolEquipsDiagnostics.Value;
        if (traceEvents.Value || toolEquipsDiagnostics.Value || statusIconSnapshotLogging.Value)
        {
            _log.LogInfo(
                $"[DebugFlags] enabled: TraceEvents={traceEvents.Value}, " +
                $"ToolEquipsDiagnostics={toolEquipsDiagnostics.Value}, " +
                $"StatusIconSnapshotLogging={statusIconSnapshotLogging.Value} " +
                "(may cause frame drops; turn off for normal play).");
        }
        if (!enabled.Value)
        {
            _log.LogInfo("CrestsEvolve is disabled by configuration.");
            return;
        }

        var container = new ServiceContainer();
        var events = new GameEventHub(_log, traceEvents.Value);
        _events = events;
        var clock = new UnityClock();
        var leaseService = new InvulnerabilityLeaseService(clock);
        var bindings = GameBindingConfig.LoadOrCreate(_log);
        var resolver = new DynamicPatchResolver(_log, bindings);
        var reaperState = new ReaperStateAccessor(_log, resolver);
        var game = new ReflectionGameApi(_log, events, resolver, leaseService);
        var presenter = new LogUiPresenter(_log);
        var needleforge = new NeedleforgeAdapter(_log);
        var statusOptions = StatusIconBinder.Bind(_config, _log);
        var wandererEnhancement = new WandererEnhancementState();
        var wandererOptions = WandererBinder.Bind(_config, _log);
        var reaperOptions = ReaperBinder.Bind(_config, _log);
        var architectOptions = ArchitectBinder.Bind(_config, _log);
        var fracturedMaskOptions = FracturedMaskBinder.Bind(_config, _log);
        var reserveBindOptions = ReserveBindBinder.Bind(_config, _log);
        var passiveOptions = PassiveEffectBinder.Bind(_config, _log);
        var toolOptions = ToolEffectsBinder.Bind(_config, _log);
        var beastState = new BeastStateAccessor(_log);
        var spiritFlame = new SpiritFlameSpawner(_log);
        Action<float> addBeastDuration = seconds => beastState.AddRageTime(seconds, max: 99f);
        Action<double>? beastPredatorHit = null;
        Action<double> beastPredatorHitProxy = damage => beastPredatorHit?.Invoke(damage);
        Func<string, HealSourceKind>? witchClassify = null;
        Func<string, HealSourceKind> witchClassifyProxy = tag => witchClassify?.Invoke(tag) ?? HealSourceKind.Unknown;
        Action<double>? witchGraspHit = null;
        Action<double> witchGraspHitProxy = damage => witchGraspHit?.Invoke(damage);
        Action? witchSwiftTrigger = null;
        Action witchSwiftTriggerProxy = () => witchSwiftTrigger?.Invoke();
        var dashState = new DashStateAccessor(_log);
        var fleaBrew = new FleaBrewApplicator(_log, clock);
        var shamanFleaBrew = new FleaBrewApplicator(_log, clock, 8.0);
        Func<float> beastRemaining = () => HeroController.instance?.WarriorState.RageEffectTimeLeft ?? 0f;
        Action? reaperFireVisual = null;
        if (reaperOptions.FireBlade.FireVisualEnabled)
        {
            reaperFireVisual = () =>
            {
                try
                {
                    HeroController.instance?.GetComponent<HeroNailImbuement>()?.SetElement(NailElements.Fire);
                }
                catch (Exception ex)
                {
                    _log.LogWarning($"[ReaperSubBlade] fire visual failed: {ex.Message}");
                }
            };
        }
        var toolLevels = new ToolLevelService();
        var whiteCharmLevels = new WhiteCharmLevelDriver(
            _log, events, toolLevels, name => ToolItemManager.IsToolEquipped(name));
        _whiteCharmLevels = whiteCharmLevels;
        var toolExclusive = new ToolExclusiveCrests(toolOptions.DiceExclusiveCrest);
        Func<bool> isIoniaEquipped = () =>
        {
            try
            {
                return WhiteToolSystem.IsEquippedAnywhere("Ionia");
            }
            catch
            {
                return false;
            }
        };
        var statusLedger = new StatusIconLedger();
        var statusTextures = new StatusIconTextureService(_log, statusOptions);
        LogStatusIconPresenter.Verbose = statusIconSnapshotLogging.Value;
        LogUiPresenter.Verbose = statusIconSnapshotLogging.Value;
        var statusPresenter = new CompositeStatusIconPresenter(
            new LogStatusIconPresenter(_log),
            () => HudStatusIconHost.Instance);
        var statusProjector = new StatusIconProjector(statusLedger, statusPresenter);
        // 图标注册唯一入口：必须在 PassiveEffects（驱动/StatusIconTimer）构造前完成。
        StatusIconFeature.RegisterAllIcons(statusLedger, statusOptions, passiveOptions);
        var passiveToolWarned = false;
        Func<bool> isPassiveToolEquipped = () =>
        {
            try
            {
                return WhiteToolSystem.IsEquippedAnywhere(passiveOptions.PassiveToolName);
            }
            catch (Exception ex)
            {
                if (!passiveToolWarned)
                {
                    passiveToolWarned = true;
                    _log.LogWarning($"[Passives] passive tool gate query failed: {ex.Message}");
                }
                return false;
            }
        };
        var rageToolOptions = RageBinder.BindTool(_config);
        var rageToolWarned = false;
        RageToolBridge.IsActive = () =>
        {
            try
            {
                return WhiteToolSystem.IsEquippedAnywhere(rageToolOptions.ToolName);
            }
            catch (Exception ex)
            {
                if (!rageToolWarned)
                {
                    rageToolWarned = true;
                    _log.LogWarning($"[Rage] rage tool gate query failed: {ex.Message}");
                }
                return false;
            }
        };
        var passives = new PassiveEffects(
            passiveOptions, _log, events, statusLedger, clock, statusOptions,
            wandererOptions, wandererEnhancement, reaperOptions,
            architectOptions,
            () => game.CurrentCrestId,
            () => reaperState.IsInReaperMode(),
            () => reaperState.SecondsLeft(),
            damage => game.SpawnPlayerExplosion(damage, "architect.electrocute.explosion", (float)architectOptions.Electrocute.ExplosionRadius),
            damage => game.SpawnPlayerExplosion(damage, "reaper.fireblade.explosion", (float)reaperOptions.FireBlade.ExplosionRadius),
            reaperFireVisual,
            addBeastDuration,
            beastPredatorHitProxy,
            witchClassifyProxy,
            witchGraspHitProxy,
            witchSwiftTriggerProxy,
            dashState.IsDashSprintActive,
            () => game.AcquireInvulnerability("witch.swift-dash", 0.35),
            amount => game.AddShards(amount, "architect.first-strike"),
            spiritFlame.Spawn,
            shamanFleaBrew.Apply,
            isPassiveToolEquipped,
            beastRemaining,
            amount => game.AddSilk(amount, "witch.bind-refund"),
            amount => game.TrySpendSilk(amount, "MOT-stage-up"),
            () => game.CurrentSilk,
            offset => game.SetTemporaryCharmLevelOffset(offset, "MOT-004"),
            reaperState.AddReaperModeDuration,
            reaperState.ResetExtraDuration);
        ReaperPassiveBridge.IsDropRateOverrideActive = () => passives.Reaper?.Strong?.IsDropRateOverrideActive ?? false;
        ReaperPassiveBridge.SubBladeChargedAttacksRemaining = () => passives.Reaper?.SubBlade?.ChargedAttacksRemaining ?? 0;
        ReaperPassiveBridge.IsAutoCollectEnabled = () =>
            reaperOptions.Strong.Enabled && PassiveEffects.PassivesActive;
        BeastPassiveBridge.IsEnhancementActive = () => beastRemaining() > 0f;
        BeastPassiveBridge.IsDamageProtectActive = () =>
            PassiveEffects.PassivesActive &&
            string.Equals(game.CurrentCrestId, "Warrior", StringComparison.OrdinalIgnoreCase);
        BeastPassiveBridge.IsPredatorCharged = () => passives.Beast?.Predator?.IsCharged ?? false;
        BeastPassiveBridge.AcquireChargeSlashInvulnerability = () =>
            game.AcquireInvulnerability("beast.predator-charge-slash", 0.35);
        ArchitectPassiveBridge.IsToolRepairActive = () =>
            PassiveEffects.PassivesActive &&
            string.Equals(game.CurrentCrestId, "toolmaster", StringComparison.OrdinalIgnoreCase);
        WitchPassiveBridge.IsGraspCharged = () => passives.Witch?.Grasp?.IsCharged ?? false;
        WitchPassiveBridge.GraspLayers = () => passives.Witch?.Grasp?.Layers ?? 0;
        ReaperFireBladeBridge.Layers = () => passives.Reaper?.FireBlade?.Layers ?? 0;
        ReaperFireBladeBridge.DamageMultiplier = () => passives.Reaper?.FireBlade?.CurrentAttackMultiplier ?? 1.0;
        WandererPassiveBridge.IsActive = () =>
            PassiveEffects.PassivesActive &&
            string.Equals(game.CurrentCrestId, "wanderer", StringComparison.OrdinalIgnoreCase);
        WandererPassiveBridge.LayerCount = () => passives.Wanderer?.Combo.LayerCount ?? 0;
        StatusIconFeature? statusIcons = null;
        var critProbeLogged = false;
        var dice = new DiceToolState(
            statusLedger,
            () => string.Equals(
                game.CurrentCrestId,
                toolOptions.DiceExclusiveCrest,
                StringComparison.OrdinalIgnoreCase),
            () => ToolItemManager.IsToolEquipped(DiceToolState.ToolName),
            isIoniaEquipped,
            () => string.Equals(game.CurrentCrestId, "wanderer", StringComparison.OrdinalIgnoreCase),
            () => toolOptions.DiceBlockChancePercent,
            () => toolOptions.DiceCritChancePercent,
            () =>
            {
                var hc = HeroController.instance;
                var chance = hc != null ? Gameplay.WandererCritChance * hc.GetLuckModifier() : 0f;
                if (!critProbeLogged && hc != null)
                {
                    critProbeLogged = true;
                    _log.LogInfo(
                        $"[WandererPassive][probe] effectiveCritChance={chance} " +
                        $"(WandererCritChance={Gameplay.WandererCritChance}, luck={hc.GetLuckModifier()})");
                }
                return chance;
            });
        whiteCharmLevels.Start();
        var balance = BalanceBinder.Bind(_config, _log);
        var markedHealth = new MarkedHealthService(
            balance.Health,
            () => HeroController.instance?.playerData?.healthBlue ?? 0,
            () => GameManager.instance?.QueuedBlueHealth ?? 0,
            () => game.CurrentCrestId,
            amount =>
            {
                game.SetBlueHealth(amount, "marked-health");
                // 直接写 healthBlue 后立即让原版 HUD 重建面罩，保证“计算值 = 显示值”。
                game.RefreshBlueHealthHud(null, "marked-health");
            });
        markedHealth.Diagnostic = message => _log.LogInfo($"[MarkedHealth][probe] {message}");
        var markedBridge = new MarkedHealthBridge(_log, resolver, balance.Health);
        var markedFeature = new MarkedHealthFeature(
            _log,
            events,
            markedHealth,
            game,
            markedBridge.Classify,
            markedBridge.IsLifebloodSyringeEquipped,
            () => markedBridge.IsBeastEnhancementActive());
        BlueHealthTintBridge.Configure(_log);
        BlueHealthTintBridge.CurrentCrestId = () => game.CurrentCrestId;
        BlueHealthHudRebuildDriver.Configure(_log);
        _markedHealth = markedHealth;
        _markedBridge = markedBridge;
        _markedFeature = markedFeature;

        var rageBehaviors = new RageBehaviorRegistry();
        Func<bool> rageGate(Func<bool> gate) => () => gate() && RageToolBridge.IsActive();
        rageBehaviors.Register(new DefaultRageBehavior(
            autoSuperRageEnabled: balance.Rage.AutoSuperRageEnabled,
            resetBonusOnDamage: balance.Rage.ResetBonusOnDamage,
            superRageDurationSeconds: balance.Rage.SuperRageDurationSeconds,
            attacksPerBonus: balance.Rage.AttacksPerBonus,
            gateActive: () => PassiveEffects.PassivesActive && RageToolBridge.IsActive()));
        rageBehaviors.Register(new HunterRageBehavior(
            balance.Hunter,
            rageGate(() => passives.Hunter?.Gate.IsActive ?? false)));
        rageBehaviors.Register(new ReaperRageBehavior(
            rageGate(() => passives.Reaper?.Gate.IsActive ?? false)));
        rageBehaviors.Register(new WandererRageBehavior(
            rageGate(() => passives.Wanderer?.Gate.IsActive ?? false)));
        rageBehaviors.Register(new BeastRageBehavior(
            rageGate(() => passives.Beast?.Gate.IsActive ?? false)));
        rageBehaviors.Register(new WitchRageBehavior(
            rageGate(() => passives.Witch?.Gate.IsActive ?? false)));
        rageBehaviors.Register(new ArchitectRageBehavior(
            rageGate(() => passives.Architect?.Gate.IsActive ?? false)));
        rageBehaviors.Register(new ShamanRageBehavior(
            rageGate(() => passives.Shaman?.Gate.IsActive ?? false)));
        var fracturedMaskWarned = false;
        var rage = new RageFeature(
            _log,
            events,
            game,
            rageBehaviors,
            balance.Rage,
            hasFracturedMask: () =>
            {
                try
                {
                    // E1：碎面甲完好 = 佩戴且 SavedData.AmountLeft > 0（PlayerData.TakeHealth 置 0 损坏）。
                    var tool = Gameplay.FracturedMaskTool;
                    return tool != null && tool.IsEquipped && tool.SavedData.AmountLeft > 0;
                }
                catch (Exception ex)
                {
                    if (!fracturedMaskWarned)
                    {
                        fracturedMaskWarned = true;
                        _log.LogWarning($"[Rage] FracturedMaskTool read failed: {ex.Message}");
                    }
                    return false;
                }
            },
            hasBlueHealth: () => markedHealth.Snapshot.Blue > 0,
            currentStacks: () => passives.Hunter?.Combo.LayerCount ?? 0,
            isEnhancing: () =>
                passives.Hunter != null && passives.Hunter.Combo.LayerCount >= balance.Hunter.Level2Threshold,
            isRageToolEquipped: () => RageToolBridge.IsActive());
        _rage = rage;

        var hunterState = new HunterStateAccessor(_log);
        _hunterState = hunterState;
        WandererRageBridge.IsActive = () =>
            _rage != null &&
            _rage.CurrentMode == RageMode.Rage &&
            string.Equals(_rage.Snapshot.BehaviorCrestId, "wanderer", StringComparison.OrdinalIgnoreCase);
        WandererRageBridge.DamageMultiplier = () => balance.Rage.WandererDamageMultiplier;

        var reaperRageDriver = new ReaperRageDriver(
            _log,
            () =>
                _rage != null &&
                _rage.CurrentMode == RageMode.Rage &&
                string.Equals(_rage.Snapshot.BehaviorCrestId, "reaper", StringComparison.OrdinalIgnoreCase),
            () => reaperState.SetRageModeActive(true),
            () => reaperState.RefreshRageDuration());
        _reaperRageDriver = reaperRageDriver;

        BeastRageBridge.SetRageActive = () => beastState.SetRageStateActive(true);
        BeastRageBridge.SetHealBlocked = blocked => beastState.SetRageHealBlocked(blocked);
        var beastRageDriver = new BeastRageDriver(
            _log,
            events,
            () =>
                _rage != null &&
                (_rage.CurrentMode == RageMode.Rage || _rage.CurrentMode == RageMode.SuperRage) &&
                string.Equals(_rage.Snapshot.BehaviorCrestId, "warrior", StringComparison.OrdinalIgnoreCase),
            () => beastState.IsInRageMode(),
            () =>
                _rage != null &&
                _rage.CurrentMode == RageMode.SuperRage &&
                string.Equals(_rage.Snapshot.BehaviorCrestId, "warrior", StringComparison.OrdinalIgnoreCase),
            () => beastState.SetRageStateActive(true),
            blocked => beastState.SetRageHealBlocked(blocked));
        beastRageDriver.Start();
        _beastRageDriver = beastRageDriver;
        BeastRageBridge.IsHealBlocked = () => beastRageDriver.IsHealBlocked;

        WitchRageBridge.IsActive = () =>
            _rage != null &&
            (_rage.CurrentMode == RageMode.Rage || _rage.CurrentMode == RageMode.SuperRage) &&
            string.Equals(_rage.Snapshot.BehaviorCrestId, "witch", StringComparison.OrdinalIgnoreCase);
        WitchRageBridge.DashDamageMultiplier = () => balance.Rage.WitchDashDamageMultiplier;
        WitchRageBridge.DashSilkPerHit = () =>
            _rage != null && _rage.CurrentMode == RageMode.SuperRage ? balance.Rage.WitchDashSilkPerHit : 0;
        WitchRageBridge.BindDamageMultiplier = () =>
            _rage != null && _rage.CurrentMode == RageMode.SuperRage
                ? balance.Rage.WitchSuperRageBindDamageMultiplier
                : 1.5; // WIT-022 普通亡怒 ×1.5 / WIT-025 超级亡怒 ×2
        WitchRageBridge.BindRangeMultiplier = () =>
            _rage != null && _rage.CurrentMode == RageMode.SuperRage
                ? balance.Rage.WitchSuperRageBindRangeMultiplier
                : 1.5;
        WitchRageBridge.SawbladeCritChance = () => balance.Rage.WitchSawbladeCritChance;
        WitchRageBridge.SawbladeToolId = () => balance.Rage.WitchSawbladeToolId;
        ArchitectRageBridge.IsActive = () =>
            _rage != null &&
            _rage.CurrentMode == RageMode.Rage &&
            string.Equals(_rage.Snapshot.BehaviorCrestId, "toolmaster", StringComparison.OrdinalIgnoreCase);
        ArchitectRageBridge.ToolDamageMultiplier = () => balance.Rage.ArchitectToolDamageMultiplier;
        ArchitectRageBridge.IsSuperRageActive = () =>
            _rage != null &&
            _rage.CurrentMode == RageMode.SuperRage &&
            string.Equals(_rage.Snapshot.BehaviorCrestId, "toolmaster", StringComparison.OrdinalIgnoreCase);
        ArchitectRageBridge.ToolSilkPerHit = () => balance.Rage.ArchitectToolSilkPerHit;
        ShamanRageBridge.IsActive = () =>
            _rage != null &&
            _rage.CurrentMode == RageMode.Rage &&
            string.Equals(_rage.Snapshot.BehaviorCrestId, "spell", StringComparison.OrdinalIgnoreCase);
        ShamanRageBridge.CritChance = () => balance.Rage.ShamanCritChance;
        ShamanRageBridge.WaveSilkPerHit = () => balance.Rage.ShamanWaveSilkPerHit;
        ShamanRageBridge.IsSuperRageActive = () =>
            _rage != null &&
            _rage.CurrentMode == RageMode.SuperRage &&
            string.Equals(_rage.Snapshot.BehaviorCrestId, "spell", StringComparison.OrdinalIgnoreCase);

        WandererSuperRageBridge.IsActive = () =>
            _rage != null &&
            _rage.CurrentMode == RageMode.SuperRage &&
            string.Equals(_rage.Snapshot.BehaviorCrestId, "wanderer", StringComparison.OrdinalIgnoreCase);
        WandererSuperRageBridge.BonusCount = () => _rage != null ? _rage.Snapshot.BonusCount : 0;
        WandererSuperRageBridge.CritPerBonus = () => balance.Rage.WandererSuperRageCritPerBonus;
        ReaperSuperRageBridge.IsActive = () =>
            _rage != null &&
            _rage.CurrentMode == RageMode.SuperRage &&
            string.Equals(_rage.Snapshot.BehaviorCrestId, "reaper", StringComparison.OrdinalIgnoreCase);
        ReaperSuperRageBridge.ExplosionDamageMultiplier = () => balance.Rage.ReaperExplosionDamageMultiplier;
        ReaperSuperRageBridge.ExplosionRadius = () => (float)balance.Rage.ReaperExplosionRadius;
        ReaperSuperRageBridge.SpawnExplosionAt = (damage, radius, position) =>
            game.SpawnPlayerExplosionAt(damage, "reaper.super-rage.explosion", radius, position);

        var hunterToolLevelProjection = new HunterToolLevelProjection(
            _log, game, passives.Hunter!, toolLevels, balance.Hunter, rage,
            hunterState, Gameplay.HunterCombo2Hits + Gameplay.HunterCombo2ExtraHits);
        _hunterToolLevelProjection = hunterToolLevelProjection;

        statusIcons = new StatusIconFeature(
            _log, events, game, statusLedger, statusOptions, passives,
            WhiteToolSystem.IsEquippedAnywhere,
            isPassiveToolEquipped,
            name => WhiteToolSystem.IsEquippedInWhiteSlot(name),
            toolLevels, toolExclusive, rage);
        if (StatusIconFeature.ShouldStart(statusOptions))
        {
            rage.Start();
            hunterToolLevelProjection.Start();
            statusIcons.Start(game.CurrentCrestId);
        }
        else
        {
            _log.LogInfo("[StatusIcons] master switch disabled; HUD icons and passive gameplay remain off.");
        }

        beastPredatorHit = damage =>
        {
            markedHealth.GrantRed(1);
            _log.LogDebug("[BeastPredator] granted 1 blue health (tinted red while Beast equipped).");
        };
        witchClassify = markedBridge.Classify;
        WitchPassiveBridge.IsBindChainActive = () => passives.Witch?.Bind?.IsChainActive ?? false;
        witchGraspHit = _ =>
        {
            markedHealth.GrantGreen(1);
            _log.LogDebug("[WitchGrasp] granted 1 blue health (tinted green while Witch equipped).");
        };
        witchSwiftTrigger = () =>
        {
            markedHealth.GrantGreen(1);
            _log.LogDebug("[WitchSwift] granted 1 blue health (tinted green while Witch equipped).");
            fleaBrew.Apply();
        };
        var pipeline = new DamagePipeline();
        var random = new UnityRandom();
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
        container.Register(markedHealth);
        container.Register(markedBridge);
        container.Register(markedFeature);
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
        container.Register(statusLedger);
        container.Register(statusOptions);
        container.Register(statusIcons);
        container.Register(rage);
        container.Register(wandererEnhancement);
        container.Register(wandererOptions);
        container.Register(passives);
        container.Register(passives.Hunter!);
        container.Register(toolLevels);
        container.Register(toolExclusive);
        container.Register(dice);

        _statusLedger = statusLedger;
        _statusProjector = statusProjector;
        _statusIcons = statusIcons;
        _wandererEnhancement = wandererEnhancement;

        needleforge.Initialize();
        _game = game;

        if (WhiteToolSystem.TryInstall(needleforge, _log))
        {
            WhiteSlotInstaller.Configure(_log);
            WhiteSlotInstaller.WhiteType = WhiteToolSystem.WhiteType;
            WhiteSlotInstaller.Enabled = true;
            _harmony.Patch(
                AccessTools.Method(typeof(ToolItemManager), "Awake"),
                postfix: new HarmonyMethod(typeof(WhiteSlotInstaller), nameof(WhiteSlotInstaller.Postfix)));

        WhiteSlotToolFilterPatch.Configure(_log);
        WhiteSlotToolFilterPatch.WhiteType = WhiteToolSystem.WhiteType;
            WhiteUniversalSlotSync.Configure(_log);
            WhiteUniversalSlotSync.WhiteType = WhiteToolSystem.WhiteType;

            _slotTypeGetter = AccessTools.PropertyGetter(typeof(InventoryToolCrestSlot), "Type");
            if (_slotTypeGetter != null)
            {
                _harmony.Patch(
                    _slotTypeGetter,
                    postfix: new HarmonyMethod(typeof(WhiteSlotToolFilterPatch), nameof(WhiteSlotToolFilterPatch.TypePostfix)));
            }
            else
            {
                _log.LogWarning("[WhiteSlotFilter] InventoryToolCrestSlot.Type getter not found; white-slot blue/yellow filter disabled.");
            }

            _crestHasSlotMethod = AccessTools.Method(typeof(InventoryItemToolManager), "CrestHasSlot");
            if (_crestHasSlotMethod != null)
            {
                _harmony.Patch(
                    _crestHasSlotMethod,
                    postfix: new HarmonyMethod(typeof(WhiteSlotToolFilterPatch), nameof(WhiteSlotToolFilterPatch.CrestHasSlotPostfix)));
            }
            else
            {
                _log.LogWarning("[WhiteSlotFilter] InventoryItemToolManager.CrestHasSlot not found; tool-list hint disabled.");
            }

            _startSelectionMethod = AccessTools.Method(
                typeof(InventoryItemToolManager),
                "StartSelection",
                new[] { typeof(InventoryToolCrestSlot) });
            if (_startSelectionMethod != null)
            {
                _harmony.Patch(
                    _startSelectionMethod,
                    prefix: new HarmonyMethod(typeof(WhiteSlotToolFilterPatch), nameof(WhiteSlotToolFilterPatch.StartSelectionPrefix)));
            }
            else
            {
                _log.LogWarning("[WhiteSlotFilter] InventoryItemToolManager.StartSelection not found; white-slot tool selection disabled.");
            }

            _endSelectionMethod = AccessTools.Method(
                typeof(InventoryItemToolManager),
                "EndSelection",
                new[] { typeof(InventoryItemTool) });
            if (_endSelectionMethod != null)
            {
                _harmony.Patch(
                    _endSelectionMethod,
                    prefix: new HarmonyMethod(typeof(WhiteSlotToolFilterPatch), nameof(WhiteSlotToolFilterPatch.EndSelectionPrefix)));
            }
            else
            {
                _log.LogWarning("[WhiteSlotFilter] InventoryItemToolManager.EndSelection not found; white-slot tool confirm disabled.");
            }

            _slotSetEquippedMethod = AccessTools.Method(
                typeof(InventoryToolCrestSlot),
                "SetEquipped",
                new[] { typeof(ToolItem), typeof(bool), typeof(bool) });
            if (_slotSetEquippedMethod != null)
            {
                _harmony.Patch(
                    _slotSetEquippedMethod,
                    postfix: new HarmonyMethod(typeof(WhiteSlotToolFilterPatch), nameof(WhiteSlotToolFilterPatch.SetEquippedPostfix)));
            }
            else
            {
                _log.LogWarning("[WhiteSlotFilter] InventoryToolCrestSlot.SetEquipped not found; white-slot cache refresh disabled.");
            }

            _placeToolMethod = AccessTools.Method(
                typeof(InventoryItemToolManager),
                "PlaceTool",
                new[] { typeof(InventoryToolCrestSlot), typeof(bool) });
            if (_placeToolMethod != null)
            {
                var placePrefix = new HarmonyMethod(
                    typeof(WhiteSlotToolFilterPatch),
                    nameof(WhiteSlotToolFilterPatch.PlaceToolPrefix))
                {
                    priority = HarmonyLib.Priority.First,
                };
                _harmony.Patch(_placeToolMethod, prefix: placePrefix);
            }
            else
            {
                _log.LogWarning("[WhiteSlotFilter] InventoryItemToolManager.PlaceTool not found; white-tool slot restriction disabled.");
            }

            _isSlotInvalidMethod = AccessTools.Method(
                typeof(InventoryToolCrestSlot),
                "IsSlotInvalid",
                new[] { typeof(ToolItemType), typeof(InventoryToolCrestSlot) });
            if (_isSlotInvalidMethod != null)
            {
                _harmony.Patch(
                    _isSlotInvalidMethod,
                    postfix: new HarmonyMethod(typeof(WhiteSlotToolFilterPatch), nameof(WhiteSlotToolFilterPatch.IsSlotInvalidPostfix)));
            }
            else
            {
                _log.LogWarning("[WhiteSlotFilter] InventoryToolCrestSlot.IsSlotInvalid not found; white-slot navigation disabled.");
            }

            _refreshToolsMethod = AccessTools.Method(
                typeof(InventoryItemToolManager),
                "RefreshTools",
                new[] { typeof(bool), typeof(bool) });
            if (_refreshToolsMethod != null)
            {
                _harmony.Patch(
                    _refreshToolsMethod,
                    postfix: new HarmonyMethod(typeof(WhiteSlotToolFilterPatch), nameof(WhiteSlotToolFilterPatch.RefreshToolsPostfix)));
            }
            else
            {
                _log.LogWarning("[WhiteSlotFilter] InventoryItemToolManager.RefreshTools(bool,bool) not found; white-slot list highlighting disabled.");
            }

            _toolUpdateEquippedDisplayMethod = AccessTools.Method(
                typeof(InventoryItemTool),
                "UpdateEquippedDisplay",
                new[] { typeof(bool) });
            if (_toolUpdateEquippedDisplayMethod != null)
            {
                _harmony.Patch(
                    _toolUpdateEquippedDisplayMethod,
                    postfix: new HarmonyMethod(typeof(WhiteSlotToolFilterPatch), nameof(WhiteSlotToolFilterPatch.UpdateEquippedDisplayPostfix)));
            }
            else
            {
                _log.LogWarning("[WhiteSlotFilter] InventoryItemTool.UpdateEquippedDisplay(bool) not found; white-slot tool highlighting disabled.");
            }

            ToolEquipsDiagnosticsPatches.Configure(_log);
            _inventorySetCurrentCrestMethod = AccessTools.Method(
                typeof(InventoryToolCrestList),
                "SetCurrentCrest",
                new[] { typeof(InventoryToolCrest), typeof(bool), typeof(bool) });
            if (_inventorySetCurrentCrestMethod != null)
            {
                _harmony.Patch(
                    _inventorySetCurrentCrestMethod,
                    postfix: new HarmonyMethod(typeof(ToolEquipsDiagnosticsPatches), nameof(ToolEquipsDiagnosticsPatches.SetCurrentCrestPostfix)));
            }
            else
            {
                _log.LogWarning("[ToolEquipsDiagnostics] InventoryToolCrestList.SetCurrentCrest not found; inventory-switch diagnostics disabled.");
            }

            _inventoryGetEquippedForSlotsMethod = AccessTools.Method(
                typeof(InventoryToolCrest),
                "GetEquippedForSlots");
            if (_inventoryGetEquippedForSlotsMethod != null)
            {
                _harmony.Patch(
                    _inventoryGetEquippedForSlotsMethod,
                    postfix: new HarmonyMethod(typeof(ToolEquipsDiagnosticsPatches), nameof(ToolEquipsDiagnosticsPatches.GetEquippedForSlotsPostfix)));
            }
            else
            {
                _log.LogWarning("[ToolEquipsDiagnostics] InventoryToolCrest.GetEquippedForSlots not found; inventory-load diagnostics disabled.");
            }

            _setEquippedCrestMethod = AccessTools.Method(
                typeof(ToolItemManager),
                "SetEquippedCrest",
                new[] { typeof(string) });
            if (_setEquippedCrestMethod != null)
            {
                _harmony.Patch(
                    _setEquippedCrestMethod,
                    prefix: new HarmonyMethod(typeof(WhiteUniversalSlotSync), nameof(WhiteUniversalSlotSync.Prefix)));
            }
            else
            {
            _log.LogWarning("[WhiteUniversalSlot] SetEquippedCrest(string) not found; white-slot sync disabled.");
        }

        WhiteToolTextPatch.Configure();
        _languageGetMethod = AccessTools.Method(
            typeof(TeamCherry.Localization.Language),
            "Get",
            new[] { typeof(string), typeof(string) });
        if (_languageGetMethod != null)
        {
            _harmony.Patch(
                _languageGetMethod,
                prefix: new HarmonyMethod(typeof(WhiteToolTextPatch), nameof(WhiteToolTextPatch.Prefix)));
        }
        else
        {
            _log.LogWarning("[IoniaDescription] Language.Get(string,string) not found; description fallback disabled.");
        }
        }

        HunterVanillaComboPreserver.LayerCount = () =>
            PassiveEffects.PassivesActive && passives.Hunter != null
                ? passives.Hunter.Combo.LayerCount
                : 0;
        _harmony.Patch(
            AccessTools.Method(typeof(HeroController), "ResetHunterUpgCrestState"),
            prefix: new HarmonyMethod(typeof(HunterVanillaComboPreserver), nameof(HunterVanillaComboPreserver.Prefix)));

        if (statusOptions.SkillSignalEnabled)
        {
            _skillSignalGo = new GameObject("CrestsEvolveSkillSignal");
            GameObject.DontDestroyOnLoad(_skillSignalGo);
            var skillSignal = _skillSignalGo.AddComponent<SkillUseSignalSource>();
            skillSignal.Initialize(_log, events, statusOptions.SkillActionCandidates);
        }

        if (StatusIconFeature.ShouldStart(statusOptions))
        {
            var rageInputOptions = RageBinder.BindInput(_config);
            if (rageInputOptions.ManualSuperRageEnabled)
            {
                _rageInputGo = new GameObject("CrestsEvolveRageInput");
                GameObject.DontDestroyOnLoad(_rageInputGo);
                var rageInput = _rageInputGo.AddComponent<RageInputSource>();
                rageInput.Initialize(
                    _log,
                    rageInputOptions.UpActionCandidates,
                    rageInputOptions.HealActionCandidates,
                    () => rage.SetManualSuperRageRequested(true));
            }

            _tickRunnerGo = new GameObject("CrestsEvolveStatusIconTick");
            GameObject.DontDestroyOnLoad(_tickRunnerGo);
            var tickRunner = _tickRunnerGo.AddComponent<StatusIconTickRunner>();

            var fracturedMask = new FracturedMaskHudDriver(
                _log, events, statusLedger, fracturedMaskOptions,
                () => ToolItemManager.IsToolEquipped(FracturedMaskHudDriver.ToolName),
                toolLevels,
                () => WhiteToolSystem.IsEquippedInWhiteSlot(FracturedMaskHudDriver.ToolName));
            fracturedMask.Start();
            _fracturedMask = fracturedMask;
            FracturedMaskBridge.IsEquipped = () => ToolItemManager.IsToolEquipped(FracturedMaskHudDriver.ToolName);
            FracturedMaskBridge.TryRepair = () => fracturedMask.TryRepair();

            var reserveBind = new ReserveBindHudDriver(
                _log, events, statusLedger, reserveBindOptions,
                () => ToolItemManager.IsToolEquipped(ReserveBindHudDriver.ToolName),
                toolLevels,
                () => WhiteToolSystem.IsEquippedInWhiteSlot(ReserveBindHudDriver.ToolName));
            reserveBind.Start();
            _reserveBind = reserveBind;
            ReserveBindBridge.IsEquipped = () => ToolItemManager.IsToolEquipped(ReserveBindHudDriver.ToolName);
            ReserveBindBridge.TryRestore = () => reserveBind.TryRestore();
            ReserveBindBridge.TryRepairTool = () =>
            {
                var tool = ToolItemManager.GetToolByName("Reserve Bind");
                if (tool == null) return false;
                var data = tool.SavedData;
                if (data.AmountLeft > 0) return false;
                tool.CollectFree(1);
                return true;
            };

            tickRunner.Register(statusIcons.Tick);
            tickRunner.Register(delta => rage.Tick(delta));
            tickRunner.Register(_ => reaperRageDriver.Tick());
            tickRunner.Register(_ => beastRageDriver.Tick());
            tickRunner.Register(_ => dice.Tick());
            _tickRunner = tickRunner;

            _toolEquipBridgeGo = new GameObject("CrestsEvolveToolEquipRefresh");
            GameObject.DontDestroyOnLoad(_toolEquipBridgeGo);
            var toolEquipBridge = _toolEquipBridgeGo.AddComponent<ToolEquipRefreshBridge>();
            toolEquipBridge.Initialize(events, statusIcons.ToolEquipDriver);

            _witchRageGo = new GameObject("CrestsEvolveWitchRage");
            GameObject.DontDestroyOnLoad(_witchRageGo);
            _witchRageGo.AddComponent<WitchBindRangeScaler>();

            var hostConfig = new StatusIconHostConfig
            {
                RowAnchorPath = statusOptions.RowAnchor,
                Spacing = statusOptions.Spacing,
                LogHierarchyProbe = statusOptions.LogHierarchyProbe,
            };
            if (!StatusIconHostConfig.TryParseOffset(statusOptions.FallbackOffset, out var fallbackOffset))
            {
                _log.LogWarning($"[StatusIcons] invalid FallbackOffset '{statusOptions.FallbackOffset}'; using default.");
                fallbackOffset = new Vector3(0f, -2.2f, 0f);
            }
            hostConfig.FallbackOffset = fallbackOffset;

            HudRootInstaller.Configure(hostConfig, statusTextures, _log);
            _harmony.Patch(
                AccessTools.Method(typeof(BindOrbHudFrame), "Awake"),
                postfix: new HarmonyMethod(typeof(HudRootInstaller), nameof(HudRootInstaller.Postfix)));
        }

        NailAttackRangePatch.Enabled = wandererOptions.Enabled;
        NailAttackRangePatch.RangeMultiplier = (float)wandererOptions.RangeMultiplierAtMax;
        _harmony.Patch(
            AccessTools.Method(typeof(NailAttackBase), "OnSlashStarting"),
            postfix: new HarmonyMethod(typeof(NailAttackRangePatch), nameof(NailAttackRangePatch.Postfix)));

        WandererAttackSpeedPatch.PerLayer = wandererOptions.AttackSpeedPerLayer;
        var luckyGetter = AccessTools.PropertyGetter(typeof(HeroController), nameof(HeroController.IsWandererLucky));
        if (luckyGetter != null)
        {
            _harmony.Patch(
                luckyGetter,
                postfix: new HarmonyMethod(typeof(WandererLuckyPatch), nameof(WandererLuckyPatch.Postfix)));
        }
        else
        {
            _log.LogWarning("[WandererPassive] IsWandererLucky getter not found; harp extension disabled.");
        }

        var nailParryMethod = AccessTools.Method(typeof(HeroController), nameof(HeroController.NailParry));
        if (nailParryMethod != null)
        {
            _harmony.Patch(
                nailParryMethod,
                postfix: new HarmonyMethod(typeof(WandererParryCritPatch), nameof(WandererParryCritPatch.Postfix)));
        }
        else
        {
            _log.LogWarning("[WandererPassive] NailParry not found; parry crit disabled.");
        }

        var attackSpeedGetters = new[]
        {
            AccessTools.PropertyGetter(typeof(HeroControllerConfig), "AttackDuration"),
            AccessTools.PropertyGetter(typeof(HeroControllerConfig), "AttackRecoveryTime"),
            AccessTools.PropertyGetter(typeof(HeroControllerConfig), "AttackCooldownTime"),
            AccessTools.PropertyGetter(typeof(HeroControllerConfig), "QuickAttackCooldownTime"),
            AccessTools.PropertyGetter(typeof(HeroController), "CurrentNailChargeTime"),
            AccessTools.PropertyGetter(typeof(HeroController), "CurrentNailChargeBeginTime"),
        };
        foreach (var getter in attackSpeedGetters)
        {
            if (getter == null)
            {
                _log.LogWarning("[WandererPassive] one attack-speed getter was not resolved; that timing is not accelerated.");
                continue;
            }
            _harmony.Patch(
                getter,
                postfix: new HarmonyMethod(typeof(WandererAttackSpeedPatch), nameof(WandererAttackSpeedPatch.Postfix)));
            _harmony.Patch(
                getter,
                postfix: new HarmonyMethod(typeof(ReaperSubBladeAttackSpeedPatch), nameof(ReaperSubBladeAttackSpeedPatch.Postfix)));
        }

        ReaperSubBladeAttackSpeedPatch.Bonus = reaperOptions.SubBlade.AttackSpeedBonus;
        var reaperDropsField = resolver.ResolveField("player.reaper.bundle.probabilities");
        if (reaperDropsField == null)
        {
            _log.LogWarning("[ReaperStrong] reaperBundleDrops binding unresolved; silk drop override disabled.");
        }
        ReaperSilkDropProbabilityPatch.Enabled = reaperOptions.Strong.Enabled && reaperDropsField != null;
        var reaperPayout = resolver.Resolve("player.reaper.payout");
        if (reaperPayout != null)
        {
            _harmony.Patch(
                reaperPayout,
                prefix: new HarmonyMethod(typeof(ReaperSilkDropProbabilityPatch), nameof(ReaperSilkDropProbabilityPatch.Prefix)),
                finalizer: new HarmonyMethod(typeof(ReaperSilkDropProbabilityPatch), nameof(ReaperSilkDropProbabilityPatch.Restore)));
            _reaperPayoutMethod = reaperPayout;
        }
        else
        {
            _log.LogWarning("[ReaperStrong] GetReaperPayout binding unresolved; silk drop override disabled.");
        }

        ReaperSilkBundleAutoCollect.Enabled = reaperOptions.Strong.Enabled;
        var objectPoolAdd = AccessTools.Method(typeof(ObjectPool), "AddSpawnedObject");
        if (objectPoolAdd != null)
        {
            _harmony.Patch(
                objectPoolAdd,
                postfix: new HarmonyMethod(typeof(ReaperSilkBundleAutoCollect), nameof(ReaperSilkBundleAutoCollect.Postfix)));
        }
        else
        {
            _log.LogWarning("[ReaperStrong] ObjectPool.AddSpawnedObject not found; silk bundle auto-collect disabled.");
        }

        BeastRageDamageProtectPatch.Configure(_log);
        BeastRageDamageProtectPatch.IsActive = () => BeastPassiveBridge.IsDamageProtectActive();
        BeastRageFlashSuppressPatch.Configure(_log);
        _bindOrbPlayFrameAnimMethod = AccessTools.Method(
            typeof(BindOrbHudFrame),
            "PlayFrameAnim",
            new[] { typeof(string), typeof(int) });
        if (_bindOrbPlayFrameAnimMethod != null)
        {
            _harmony.Patch(
                _bindOrbPlayFrameAnimMethod,
                prefix: new HarmonyMethod(typeof(BeastRageFlashSuppressPatch), nameof(BeastRageFlashSuppressPatch.Prefix)));
        }
        else
        {
            _log.LogWarning("[BeastRageFlash] BindOrbHudFrame.PlayFrameAnim not found; flash suppression disabled.");
        }
        BeastRageBindFsmPatch.Configure(_log);
        BeastRageBindFsmPatch.Enabled = true;

        MultibindFsmPatch.Configure(_log);
        MultibindFsmPatch.GetLevel = name => toolLevels.EffectiveLevel(name);
        MultibindFsmPatch.IsEquippedInWhiteSlot = name => WhiteToolSystem.IsEquippedInWhiteSlot(name);
        MultibindFsmPatch.IsEquipped = name => ToolItemManager.IsToolEquipped(name);
        QuickbindFsmPatch.Configure(_log);
        QuickbindFsmPatch.GetLevel = name => toolLevels.EffectiveLevel(name);
        QuickbindFsmPatch.IsEquippedInWhiteSlot = name => WhiteToolSystem.IsEquippedInWhiteSlot(name);
        QuickbindFsmPatch.IsEquipped = name => ToolItemManager.IsToolEquipped(name);
        SprintmasterFsmPatch.Configure(_log);
        SprintmasterFsmPatch.GetLevel = name => toolLevels.EffectiveLevel(name);
        SprintmasterFsmPatch.IsEquipped = name => ToolItemManager.IsToolEquipped(name);
        ScuttleBindMovePatch.Configure(_log);
        ScuttleBindMovePatch.IsEquippedInWhiteSlot = name => WhiteToolSystem.IsEquippedInWhiteSlot(name);
        MagnetiteDiceMagnetPatch.Configure(_log);
        MagnetiteDiceMagnetPatch.GetLevel = name => toolLevels.EffectiveLevel(name);
        MagnetiteDiceMagnetPatch.IsEquippedInWhiteSlot = name => WhiteToolSystem.IsEquippedInWhiteSlot(name);
        _playMakerStartMethod = AccessTools.Method(typeof(PlayMakerFSM), "Start");
        if (_playMakerStartMethod != null)
        {
            _harmony.Patch(
                _playMakerStartMethod,
                postfix: new HarmonyMethod(typeof(BeastRageBindFsmPatch), nameof(BeastRageBindFsmPatch.Postfix)));
            _harmony.Patch(
                _playMakerStartMethod,
                postfix: new HarmonyMethod(typeof(MultibindFsmPatch), nameof(MultibindFsmPatch.OnFsmStart)));
            _harmony.Patch(
                _playMakerStartMethod,
                postfix: new HarmonyMethod(typeof(QuickbindFsmPatch), nameof(QuickbindFsmPatch.OnFsmStart)));
            _harmony.Patch(
                _playMakerStartMethod,
                postfix: new HarmonyMethod(typeof(SprintmasterFsmPatch), nameof(SprintmasterFsmPatch.OnFsmStart)));
            _harmony.Patch(
                _playMakerStartMethod,
                postfix: new HarmonyMethod(typeof(ScuttleBindMovePatch), nameof(ScuttleBindMovePatch.OnFsmStart)));
        }
        else
        {
            _log.LogWarning("[BeastRageBind/Multibind] PlayMakerFSM.Start not found; FSM hooks disabled.");
        }

        PatchBluePostfix(
            AccessTools.Method(typeof(HeroController), "GetRageModeHealCap"),
            typeof(MultibindFsmPatch),
            nameof(MultibindFsmPatch.RageHealCapPostfix),
            "GetRageModeHealCap");
        PatchBluePostfix(
            AccessTools.Method(typeof(HeroController), "GetWitchHealCap"),
            typeof(MultibindFsmPatch),
            nameof(MultibindFsmPatch.WitchHealCapPostfix),
            "GetWitchHealCap");
        PatchBluePostfix(
            AccessTools.PropertyGetter(typeof(PlayerData), "CurrentSilkRegenMax"),
            nameof(BlueToolEffectPatches.SilkRegenMaxPostfix),
            "PlayerData.CurrentSilkRegenMax");
        PatchBluePostfix(
            AccessTools.PropertyGetter(typeof(Gameplay), "WhiteRingSilkRegenTimeMultiplier"),
            nameof(BlueToolEffectPatches.WhiteRingSpeedMultiplierPostfix),
            "Gameplay.WhiteRingSilkRegenTimeMultiplier");
        PatchBluePrefix(
            AccessTools.Method(typeof(SilkSpool), "SetRegen"),
            nameof(BlueToolEffectPatches.SilkSpoolSetRegenPrefix),
            "SilkSpool.SetRegen");
        PatchBluePostfix(
            AccessTools.PropertyGetter(typeof(PlayerData), "CurrentSilkMax"),
            nameof(BlueToolEffectPatches.SilkMaxPostfix),
            "PlayerData.CurrentSilkMax");
        var drawSpool = AccessTools.Method(typeof(SilkSpool), "DrawSpool", new[] { typeof(int) });
        if (drawSpool != null)
        {
            _harmony.Patch(
                drawSpool,
                prefix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.DrawSpoolPrefix)));
            _blueToolEffectMethods.Add(drawSpool);
        }
        else
        {
            _log.LogWarning("[BlueToolEffects] SilkSpool.DrawSpool(int) not found; spool extender UI sync disabled.");
        }
        var brollyHit = AccessTools.Method(typeof(HealthManager), "Hit", new[] { typeof(HitInstance) });
        if (brollyHit != null)
        {
            _harmony.Patch(
                brollyHit,
                prefix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.BrollyHitPrefix)),
                postfix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.BrollyHitPostfix)));
            _harmony.Patch(
                brollyHit,
                prefix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.DazzleHitPrefix)));
            _harmony.Patch(
                brollyHit,
                prefix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.BellBindHitPrefix)));
            _blueToolEffectMethods.Add(brollyHit);
        }
        else
        {
            _log.LogWarning("[BlueToolEffects] HealthManager.Hit not found; Brolly/Dazzle upgrades disabled.");
        }

        _damageEnemiesDoDamageMethod = AccessTools.Method(
            typeof(DamageEnemies),
            "DoDamage",
            new[] { typeof(GameObject), typeof(bool) });
        if (_damageEnemiesDoDamageMethod != null)
        {
            _harmony.Patch(
                _damageEnemiesDoDamageMethod,
                prefix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.DoDamagePrefix)),
                postfix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.DoDamagePostfix)),
                finalizer: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.DoDamageFinalizer)));
        }
        else
        {
            _log.LogWarning("[BlueToolEffects] DamageEnemies.DoDamage not found; dice crit window disabled.");
        }
        var blueTakeDamage = AccessTools.Method(typeof(HeroController), "TakeDamage");
        if (blueTakeDamage != null)
        {
            _harmony.Patch(
                blueTakeDamage,
                postfix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.DazzleWhiteTakeDamagePostfix)));
            _harmony.Patch(
                blueTakeDamage,
                prefix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.RevengeCrystalTakeDamagePrefix)),
                postfix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.RevengeCrystalTakeDamagePostfix)));
            _blueToolEffectMethods.Add(blueTakeDamage);
        }
        else
        {
            _log.LogWarning("[BlueToolEffects] HeroController.TakeDamage not found; Dazzle white / Revenge Crystal L2-L3 disabled.");
        }
        // Revenge Crystal L2/L3 受击补足：除 TakeDamage（敌人/自伤）外，
        // 尖刺/酸液/冰冻等直接伤害走 HeroController.DoSpecialDamage，
        // 原版冰雕在两条路径都会出现，补足必须覆盖两条路径。
        var blueSpecialDamage = AccessTools.Method(typeof(HeroController), "DoSpecialDamage");
        if (blueSpecialDamage != null)
        {
            _harmony.Patch(
                blueSpecialDamage,
                prefix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.RevengeCrystalTakeDamagePrefix)),
                postfix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.RevengeCrystalSpecialDamagePostfix)));
            _blueToolEffectMethods.Add(blueSpecialDamage);
        }
        else
        {
            _log.LogWarning("[BlueToolEffects] HeroController.DoSpecialDamage not found; Revenge Crystal hazard damage extras disabled.");
        }
        PatchBluePrefix(
            AccessTools.Method(typeof(PlayerData), "AddShards"),
            nameof(BlueToolEffectPatches.ShardsAddPrefix),
            "PlayerData.AddShards");
        PatchBluePrefix(
            AccessTools.Method(typeof(HealthManager), "SpawnCurrency"),
            nameof(BlueToolEffectPatches.ShardInstantPickupPrefix),
            "HealthManager.SpawnCurrency");
        PatchBluePrefix(
            AccessTools.Method(typeof(HeroController), "AddGeo"),
            nameof(BlueToolEffectPatches.GeoAddPrefix),
            "HeroController.AddGeo");
        PatchBluePostfix(
            AccessTools.Method(typeof(HeroController), "GetMaxFallVelocity"),
            nameof(BlueToolEffectPatches.MaxFallVelocityPostfix),
            "HeroController.GetMaxFallVelocity");
        PatchBluePostfix(
            AccessTools.PropertyGetter(typeof(Gameplay), "WeightedAnkletDmgKnockbackMult"),
            nameof(BlueToolEffectPatches.WeightedKnockbackMultPostfix),
            "Gameplay.WeightedAnkletDmgKnockbackMult");
        PatchBluePostfix(
            AccessTools.PropertyGetter(typeof(Gameplay), "WeightedAnkletDmgInvulnMult"),
            nameof(BlueToolEffectPatches.WeightedInvulnMultPostfix),
            "Gameplay.WeightedAnkletDmgInvulnMult");
        PatchBluePostfix(
            AccessTools.PropertyGetter(typeof(Gameplay), "BarbedWireDamageDealtMultiplier"),
            nameof(BlueToolEffectPatches.BarbedWireDealtMultPostfix),
            "Gameplay.BarbedWireDamageDealtMultiplier");
        PatchBluePostfix(
            AccessTools.PropertyGetter(typeof(Gameplay), "BarbedWireDamageTakenMultiplier"),
            nameof(BlueToolEffectPatches.BarbedWireTakenMultPostfix),
            "Gameplay.BarbedWireDamageTakenMultiplier");
        PatchBluePostfix(
            AccessTools.PropertyGetter(typeof(Gameplay), "DeadPurseHoldPercent"),
            nameof(BlueToolEffectPatches.DeadPurseHoldPercentPostfix),
            "Gameplay.DeadPurseHoldPercent");
        PatchBluePrefix(
            AccessTools.Method(typeof(HeroController), "CocoonBroken", new[] { typeof(bool), typeof(bool) }),
            nameof(BlueToolEffectPatches.CocoonBrokenMinOneCocoonPrefix),
            "HeroController.CocoonBroken");
        PatchBluePostfix(
            AccessTools.PropertyGetter(typeof(Gameplay), "ToolReplenishCost"),
            nameof(BlueToolEffectPatches.ToolReplenishCostPostfix),
            "Gameplay.ToolReplenishCost");
        PatchBluePostfix(
            AccessTools.PropertyGetter(typeof(ToolItem), "ReplenishUsageMultiplier"),
            nameof(BlueToolEffectPatches.ReplenishUsageMultiplierPostfix),
            "ToolItem.ReplenishUsageMultiplier");
        PatchBluePostfix(
            AccessTools.Method(typeof(HeroController), "GetLuckyDiceShieldThreshold"),
            nameof(BlueToolEffectPatches.LuckyDiceThresholdPostfix),
            "HeroController.GetLuckyDiceShieldThreshold");
        var luckyDiceTakeDamage = AccessTools.Method(typeof(HeroController), "TakeDamage");
        if (luckyDiceTakeDamage != null)
        {
            _harmony.Patch(
                luckyDiceTakeDamage,
                prefix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.LuckyDiceTakeDamagePrefix)),
                postfix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.LuckyDiceTakeDamagePostfix)));
            _blueToolEffectMethods.Add(luckyDiceTakeDamage);
        }
        else
        {
            _log.LogWarning("[BlueToolEffects] HeroController.TakeDamage not found; Magnetite Dice white no-reset disabled.");
        }
        PatchBluePostfix(
            AccessTools.PropertyGetter(typeof(HeroController), nameof(HeroController.IsWandererLucky)),
            nameof(BlueToolEffectPatches.IsWandererLuckyDicePostfix),
            "HeroController.IsWandererLucky");
        PatchBluePostfix(
            AccessTools.PropertyGetter(typeof(Gameplay), "WandererCritChance"),
            nameof(BlueToolEffectPatches.WandererCritChanceDicePostfix),
            "Gameplay.WandererCritChance");
        PatchBluePostfix(
            AccessTools.Method(typeof(HeroController), "GetLuckModifier"),
            nameof(BlueToolEffectPatches.GetLuckModifierDicePostfix),
            "HeroController.GetLuckModifier");
        PatchBluePrefix(
            AccessTools.Method(typeof(HeroController), "HeroDashPressed"),
            nameof(BlueToolEffectPatches.ScuttleHeroDashPressedPrefix),
            "HeroController.HeroDashPressed");
        PatchBluePostfix(
            AccessTools.Method(typeof(HeroController), "Update"),
            nameof(BlueToolEffectPatches.WallclingUpdatePostfix),
            "HeroController.Update");
        PatchBluePostfix(
            AccessTools.PropertyGetter(typeof(Gameplay), "MusicianCharmNeedolinRangeMult"),
            nameof(BlueToolEffectPatches.MusicianRangeMultPostfix),
            "Gameplay.MusicianCharmNeedolinRangeMult");
        PatchBluePostfix(
            AccessTools.PropertyGetter(typeof(Gameplay), "MusicianCharmSilkDrainTimeMult"),
            nameof(BlueToolEffectPatches.MusicianDrainTimeMultPostfix),
            "Gameplay.MusicianCharmSilkDrainTimeMult");
        PatchBluePostfix(
            AccessTools.PropertyGetter(typeof(CheatManager), "IsSilkDrainDisabled"),
            nameof(BlueToolEffectPatches.SilkDrainDisabledPostfix),
            "CheatManager.IsSilkDrainDisabled");
        PatchBluePostfix(
            AccessTools.PropertyGetter(typeof(Gameplay), "ThiefCharmGeoSmallIncrease"),
            nameof(BlueToolEffectPatches.ThiefSmallGeoIncreasePostfix),
            "Gameplay.ThiefCharmGeoSmallIncrease");
        PatchBluePostfix(
            AccessTools.PropertyGetter(typeof(Gameplay), "ThiefCharmGeoMedIncrease"),
            nameof(BlueToolEffectPatches.ThiefMedGeoIncreasePostfix),
            "Gameplay.ThiefCharmGeoMedIncrease");
        PatchBluePostfix(
            AccessTools.PropertyGetter(typeof(Gameplay), "ThiefCharmGeoLargeIncrease"),
            nameof(BlueToolEffectPatches.ThiefLargeGeoIncreasePostfix),
            "Gameplay.ThiefCharmGeoLargeIncrease");
        PatchBluePostfix(
            AccessTools.PropertyGetter(typeof(Gameplay), "ThiefCharmGeoLoss"),
            nameof(BlueToolEffectPatches.ThiefGeoLossPostfix),
            "Gameplay.ThiefCharmGeoLoss");
        PatchBluePostfix(
            AccessTools.PropertyGetter(typeof(Gameplay), "ThiefCharmGeoLossLooseChance"),
            nameof(BlueToolEffectPatches.ThiefGeoLossLooseChancePostfix),
            "Gameplay.ThiefCharmGeoLossLooseChance");
        var magnetToolEquips = AccessTools.Method(typeof(CurrencyObjectBase), "OnToolEquipsUpdated");
        if (magnetToolEquips != null)
        {
            _harmony.Patch(
                magnetToolEquips,
                prefix: new HarmonyMethod(typeof(MagnetiteDiceMagnetPatch), nameof(MagnetiteDiceMagnetPatch.OnToolEquipsUpdatedPrefix)));
            _blueToolEffectMethods.Add(magnetToolEquips);
        }
        else
        {
            _log.LogWarning("[MagnetiteDice] CurrencyObjectBase.OnToolEquipsUpdated not found; magnet acceleration disabled.");
        }
        var magnetToolEquipped = AccessTools.Method(typeof(CurrencyObjectBase), "MagnetToolIsEquipped");
        if (magnetToolEquipped != null)
        {
            _harmony.Patch(
                magnetToolEquipped,
                postfix: new HarmonyMethod(typeof(MagnetiteDiceMagnetPatch), nameof(MagnetiteDiceMagnetPatch.MagnetToolIsEquippedPostfix)));
            _blueToolEffectMethods.Add(magnetToolEquipped);
        }
        else
        {
            _log.LogWarning("[MagnetiteDice] CurrencyObjectBase.MagnetToolIsEquipped not found; Rosary Magnet white shards disabled.");
        }
        events.ToolEquipsChanged += OnMultibindRefresh;
        events.CrestChanged += OnMultibindRefresh;
        events.SceneChanged += OnMultibindRefresh;
        _takeDamageMethod = AccessTools.Method(typeof(HeroController), "TakeDamage");
        if (_takeDamageMethod != null)
        {
            _harmony.Patch(
                _takeDamageMethod,
                prefix: new HarmonyMethod(typeof(BeastRageDamageProtectPatch), nameof(BeastRageDamageProtectPatch.Prefix)),
                postfix: new HarmonyMethod(typeof(BeastRageDamageProtectPatch), nameof(BeastRageDamageProtectPatch.Postfix)));
        }
        else
        {
            _log.LogWarning("[Beast] HeroController.TakeDamage not found; rage damage protection disabled.");
        }

        if (_hitMethod == null)
        {
            _hitMethod = AccessTools.Method(typeof(HealthManager), "Hit", new[] { typeof(HitInstance) });
        }
        if (_hitMethod != null)
        {
            _harmony.Patch(
                _hitMethod,
                prefix: new HarmonyMethod(typeof(BeastPredatorDamagePatch), nameof(BeastPredatorDamagePatch.Prefix)));
            _harmony.Patch(
                _hitMethod,
                prefix: new HarmonyMethod(typeof(WitchGraspDamagePatch), nameof(WitchGraspDamagePatch.Prefix)));
            _harmony.Patch(
                _hitMethod,
                prefix: new HarmonyMethod(typeof(WitchGraspDownslashDamagePatch), nameof(WitchGraspDownslashDamagePatch.Prefix)));
            _harmony.Patch(
                _hitMethod,
                prefix: new HarmonyMethod(typeof(WandererRageDamagePatch), nameof(WandererRageDamagePatch.Prefix)));
            _harmony.Patch(
                _hitMethod,
                prefix: new HarmonyMethod(typeof(WitchRageDamagePatch), nameof(WitchRageDamagePatch.Prefix)));
            _harmony.Patch(
                _hitMethod,
                prefix: new HarmonyMethod(typeof(ArchitectRageDamagePatch), nameof(ArchitectRageDamagePatch.Prefix)));
            _harmony.Patch(
                _hitMethod,
                prefix: new HarmonyMethod(typeof(ShamanRageDamagePatch), nameof(ShamanRageDamagePatch.Prefix)));
        }
        else
        {
            _log.LogWarning("[Beast] HealthManager.Hit not found; predator damage multiplier disabled.");
        }

        _playerTakeHealthMethod = AccessTools.Method(
            typeof(PlayerData),
            "TakeHealth",
            new[] { typeof(int), typeof(bool), typeof(bool) });
        if (_playerTakeHealthMethod != null)
        {
            _harmony.Patch(
                _playerTakeHealthMethod,
                prefix: new HarmonyMethod(typeof(FracturedMaskBreakPatch), nameof(FracturedMaskBreakPatch.Prefix)),
                postfix: new HarmonyMethod(typeof(FracturedMaskBreakPatch), nameof(FracturedMaskBreakPatch.Postfix)));
        }
        else
        {
            _log.LogWarning("[FracturedMask] PlayerData.TakeHealth not found; break auto-repair disabled.");
        }

        _reserveBindSetter = AccessTools.PropertySetter(typeof(ToolItem), "SavedData");
        if (_reserveBindSetter != null)
        {
            _harmony.Patch(
                _reserveBindSetter,
                prefix: new HarmonyMethod(typeof(ReserveBindFreeBindPatch), nameof(ReserveBindFreeBindPatch.Prefix)),
                postfix: new HarmonyMethod(typeof(ReserveBindFreeBindPatch), nameof(ReserveBindFreeBindPatch.Postfix)));
            _harmony.Patch(
                _reserveBindSetter,
                prefix: new HarmonyMethod(typeof(DeadPurseAutoRepairPatch), nameof(DeadPurseAutoRepairPatch.Prefix)),
                postfix: new HarmonyMethod(typeof(DeadPurseAutoRepairPatch), nameof(DeadPurseAutoRepairPatch.Postfix)));
        }
        else
        {
            _log.LogWarning("[ReserveBind/DeadPurse] ToolItem.SavedData setter not found; free-bind/auto-repair restore disabled.");
        }

        _downspikeStartMethod = AccessTools.Method(typeof(Downspike), "StartSlash");
        if (_downspikeStartMethod != null)
        {
            _harmony.Patch(
                _downspikeStartMethod,
                postfix: new HarmonyMethod(typeof(BeastDownspikeInvulnPatch), nameof(BeastDownspikeInvulnPatch.Postfix)));
        }
        else
        {
            _log.LogWarning("[Beast] Downspike.StartSlash not found; downspike invulnerability disabled.");
        }

        if (_slashStartingMethod != null)
        {
            _harmony.Patch(
                _slashStartingMethod,
                postfix: new HarmonyMethod(typeof(ReaperChargeSlashScalePatch), nameof(ReaperChargeSlashScalePatch.Postfix)));
            _harmony.Patch(
                _slashStartingMethod,
                postfix: new HarmonyMethod(typeof(BeastPredatorChargeSlashInvulnPatch), nameof(BeastPredatorChargeSlashInvulnPatch.Postfix)));
        }
        else
        {
            _log.LogWarning("[WitchGrasp] NailAttackBase.OnSlashStarting not found; grasp range bonus disabled.");
        }

        ReaperChargeSlashScalePatch.IsReaperModeActive = () => reaperState.IsInReaperMode();

        _takeSilkMethod = AccessTools.Method(
            typeof(HeroController),
            "TakeSilk",
            new[] { typeof(int), typeof(SilkSpool.SilkTakeSource) });
        if (_takeSilkMethod != null)
        {
            _harmony.Patch(
                _takeSilkMethod,
                prefix: new HarmonyMethod(typeof(WitchTakeSilkCostPatch), nameof(WitchTakeSilkCostPatch.Prefix)));
        }
        else
        {
            _log.LogWarning("[WitchBind] HeroController.TakeSilk not found; chain cost reduction disabled.");
        }

        _dashMethod = AccessTools.Method(typeof(HeroController), "Dash");
        if (_dashMethod != null)
        {
            DashSignalPatch.DashStarted = events.PublishDashStarted;
            _harmony.Patch(
                _dashMethod,
                postfix: new HarmonyMethod(typeof(DashSignalPatch), nameof(DashSignalPatch.Postfix)));
            _harmony.Patch(
                _dashMethod,
                postfix: new HarmonyMethod(typeof(WitchRageDashPatch), nameof(WitchRageDashPatch.Postfix)));
        }
        else
        {
            _log.LogWarning("[WitchSwift] HeroController.Dash not found; dash stacking disabled.");
        }

        resolver.Resolve("player.tool.fire-imbue"); // 记录绑定状态到 binding-report（火刀视觉已按 E1 直接接线）
        _hitMethod = AccessTools.Method(typeof(HealthManager), "Hit", new[] { typeof(HitInstance) });
        if (_hitMethod != null)
        {
            _harmony.Patch(
                _hitMethod,
                prefix: new HarmonyMethod(typeof(ReaperFireBladeDamagePatch), nameof(ReaperFireBladeDamagePatch.Prefix)));
            HunterRageDamagePatch.IsActive = () =>
                _rage != null &&
                _rage.CurrentMode == RageMode.SuperRage &&
                string.Equals(_rage.Snapshot.BehaviorCrestId, "hunter", StringComparison.OrdinalIgnoreCase);
            HunterRageDamagePatch.FlatDamageBonus = () =>
                _rage != null ? _rage.Snapshot.BonusCount * balance.Hunter.SuperRageFlatDamagePerBonus : 0;
            _harmony.Patch(
                _hitMethod,
                prefix: new HarmonyMethod(typeof(HunterRageDamagePatch), nameof(HunterRageDamagePatch.Prefix)));
            _harmony.Patch(
                _hitMethod,
                prefix: new HarmonyMethod(typeof(WandererSuperRageCritPatch), nameof(WandererSuperRageCritPatch.Prefix)));
            _harmony.Patch(
                _hitMethod,
                prefix: new HarmonyMethod(typeof(ReaperSuperRagePatch), nameof(ReaperSuperRagePatch.Prefix)),
                postfix: new HarmonyMethod(typeof(ReaperSuperRagePatch), nameof(ReaperSuperRagePatch.Postfix)));
            _harmony.Patch(
                _hitMethod,
                postfix: new HarmonyMethod(typeof(ArchitectSuperRageToolSilkPatch), nameof(ArchitectSuperRageToolSilkPatch.Postfix)));
        }
        else
        {
            _log.LogWarning("[ReaperSubBlade] HealthManager.Hit(HitInstance) not found; passive damage bonus disabled.");
        }

        _bindCompletedMethod = AccessTools.Method(typeof(HeroController), "BindCompleted");
        if (_bindCompletedMethod != null)
        {
            _harmony.Patch(
                _bindCompletedMethod,
                postfix: new HarmonyMethod(typeof(ReaperSuperRageBindCritPatch), nameof(ReaperSuperRageBindCritPatch.Postfix)));
        }
        else
        {
            _log.LogWarning("[ReaperSuperRage] HeroController.BindCompleted not found; bind-charge crit disabled.");
        }

        _slashStartingMethod = AccessTools.Method(typeof(NailAttackBase), "OnSlashStarting");
        if (_slashStartingMethod != null)
        {
            AttackStartedSignalPatch.AttackStarted = events.PublishAttackStarted;
            _harmony.Patch(
                _slashStartingMethod,
                postfix: new HarmonyMethod(typeof(AttackStartedSignalPatch), nameof(AttackStartedSignalPatch.Postfix)));
        }
        else
        {
            _log.LogWarning("[ReaperSubBlade] NailAttackBase.OnSlashStarting not found; attack window disabled.");
        }

        _nailParryMethod = AccessTools.Method(typeof(HeroController), "NailParry");
        if (_nailParryMethod != null)
        {
            ParrySignalPatch.Parried = events.PublishParried;
            _harmony.Patch(
                _nailParryMethod,
                postfix: new HarmonyMethod(typeof(ParrySignalPatch), nameof(ParrySignalPatch.Postfix)));
        }
        else
        {
            _log.LogWarning("[ReaperSubBlade] HeroController.NailParry not found; parry consumption disabled.");
        }

        _runtime = new FeatureRuntime(_log, events, game, presenter, markedHealth, rage);
        _runtime.Start();

        _eventPatches = new GameEventPatches(_log, events, resolver, _harmony, negotiation, game);
        _eventPatches.Install();
        events.BindCompleted += ReaperSilkBundleAutoCollect.NotifyBindCompleted;
        events.BindCompleted += markedBridge.NotifyBindCompleted;
        markedHealth.Changed += OnMarkedHealthChanged;
        markedFeature.Start();
        MarkedHealthGamePatches.IsCustomModeActive = () => markedHealth.IsCustomModeActive;
        MarkedHealthGamePatches.RedirectAddBlueHealth = amount => markedHealth.TryAddBlueHealth(amount);
        MarkedHealthGamePatches.CurrentCap = () => markedHealth.CurrentCap;
        MarkedHealthGamePatches.OnBlueHealthDiscardedAtCap = amount => markedHealth.AccumulateOverflowForCurrentCrest(amount);
        MarkedHealthGamePatches.Diagnostic = message => _log.LogInfo($"[MarkedHealth][probe] {message}");
        TurnBlockedProbePatch.Configure(_log);
        _trySetCorrectFacingMethod = AccessTools.Method(
            typeof(HeroController),
            "TrySetCorrectFacing",
            new[] { typeof(bool) });
        if (_trySetCorrectFacingMethod != null)
        {
            _harmony.Patch(
                _trySetCorrectFacingMethod,
                postfix: new HarmonyMethod(
                    typeof(TurnBlockedProbePatch),
                    nameof(TurnBlockedProbePatch.TrySetCorrectFacingPostfix)));
        }
        else
        {
            _log.LogWarning("[TurnBlockedProbe] HeroController.TrySetCorrectFacing not found; probe disabled.");
        }

        _getConstantsValueOnEnterMethod = AccessTools.Method(typeof(GetConstantsValue), nameof(GetConstantsValue.OnEnter));
        if (_getConstantsValueOnEnterMethod != null)
        {
            _harmony.Patch(
                _getConstantsValueOnEnterMethod,
                prefix: new HarmonyMethod(
                    typeof(MarkedHealthGamePatches),
                    nameof(MarkedHealthGamePatches.GetConstantsValuePrefix)));
        }
        else
        {
            _log.LogWarning("[MarkedHealth] GetConstantsValue.OnEnter not found; >9 blue-mask cap disabled.");
        }

        _blueHealthMarkActiveMethod = AccessTools.Method(typeof(BlueHealth), nameof(BlueHealth.MarkActive));
        if (_blueHealthMarkActiveMethod != null)
        {
            _harmony.Patch(
                _blueHealthMarkActiveMethod,
                postfix: new HarmonyMethod(typeof(BlueHealthTintBridge), nameof(BlueHealthTintBridge.MarkActivePostfix)));
        }
        else
        {
            _log.LogWarning("[BlueHealthTint] BlueHealth.MarkActive not found; new-mask tinting disabled.");
        }

        _blueHealthCheckPoisonMethod = AccessTools.Method(typeof(BlueHealth), nameof(BlueHealth.CheckPoison));
        if (_blueHealthCheckPoisonMethod != null)
        {
            _harmony.Patch(
                _blueHealthCheckPoisonMethod,
                postfix: new HarmonyMethod(typeof(BlueHealthTintBridge), nameof(BlueHealthTintBridge.CheckPoisonPostfix)));
        }
        else
        {
            _log.LogWarning("[BlueHealthTint] BlueHealth.CheckPoison not found; poison recoloring disabled.");
        }

        _setPoisonTintOverrideMethod = AccessTools.Method(typeof(SetPoisonTintOverride), nameof(SetPoisonTintOverride.OnEnter));
        if (_setPoisonTintOverrideMethod != null)
        {
            _harmony.Patch(
                _setPoisonTintOverrideMethod,
                postfix: new HarmonyMethod(
                    typeof(BlueHealthTintBridge),
                    nameof(BlueHealthTintBridge.SetPoisonTintOverridePostfix)));
        }
        else
        {
            _log.LogWarning("[BlueHealthTint] SetPoisonTintOverride.OnEnter not found; FSM re-tint disabled.");
        }

        events.CrestChanged += OnMarkedTintCrestChanged;
        events.SceneChanged += OnMarkedTintSceneChanged;

        _addBlueHealthQueuedMethod = AccessTools.Method(typeof(GameManager), nameof(GameManager.AddBlueHealthQueued));
        if (_addBlueHealthQueuedMethod != null)
        {
            _harmony.Patch(
                _addBlueHealthQueuedMethod,
                prefix: new HarmonyMethod(typeof(MarkedHealthGamePatches), nameof(MarkedHealthGamePatches.AddBlueHealthQueuedPrefix)));
        }
        else
        {
            _log.LogWarning("[MarkedHealth] GameManager.AddBlueHealthQueued not found; custom-mode redirect disabled.");
        }

        _queueLifeBloodStateQuickMethod = AccessTools.Method(typeof(HeroController), nameof(HeroController.QueueLifeBloodStateQuick));
        if (_queueLifeBloodStateQuickMethod != null)
        {
            _harmony.Patch(
                _queueLifeBloodStateQuickMethod,
                prefix: new HarmonyMethod(typeof(MarkedHealthGamePatches), nameof(MarkedHealthGamePatches.QueueLifeBloodStateQuickPrefix)));
        }
        else
        {
            _log.LogWarning("[MarkedHealth] HeroController.QueueLifeBloodStateQuick not found; plasma block incomplete.");
        }

        _enterLifebloodStateQuickMethod = AccessTools.Method(typeof(HeroController), nameof(HeroController.EnterLifebloodStateQuick));
        if (_enterLifebloodStateQuickMethod != null)
        {
            _harmony.Patch(
                _enterLifebloodStateQuickMethod,
                prefix: new HarmonyMethod(typeof(MarkedHealthGamePatches), nameof(MarkedHealthGamePatches.EnterLifebloodStateQuickPrefix)));
        }
        else
        {
            _log.LogWarning("[MarkedHealth] HeroController.EnterLifebloodStateQuick not found; plasma block incomplete.");
        }

        _hitMaxBlueHealthMethod = AccessTools.Method(typeof(HeroController), nameof(HeroController.HitMaxBlueHealth));
        if (_hitMaxBlueHealthMethod != null)
        {
            _harmony.Patch(
                _hitMaxBlueHealthMethod,
                prefix: new HarmonyMethod(typeof(MarkedHealthGamePatches), nameof(MarkedHealthGamePatches.HitMaxBlueHealthPrefix)));
        }
        else
        {
            _log.LogWarning("[MarkedHealth] HeroController.HitMaxBlueHealth not found; plasma block incomplete.");
        }

        _toolUpgradeFeature = new ToolUpgradeFeature(
            _log, events, game, toolUpgradeService, toolLevels, balance.Tools.Upgrades);
        _toolUpgradeFeature.Start();

        ToolUpgradePatches.Configure(_log);
        ToolUpgradePatches.Resolve = tool =>
        {
            if (tool == null) return null;
            if (!game.TryGetToolColor(tool.name, out var color)) return null;
            return toolUpgradeService.Resolve(tool.name, color);
        };
        ToolUpgradePatches.ToolUsed = (toolId, binding) =>
            events.PublishToolUsed(new ToolUsedEvent(toolId, binding));

        BlueToolEffectPatches.Configure(_log);
        BlueToolEffectPatches.GetLevel = name => toolLevels.EffectiveLevel(name);
        BlueToolEffectPatches.IsEquippedInWhiteSlot = name => WhiteToolSystem.IsEquippedInWhiteSlot(name);
        events.ToolUsed += BlueToolEffectPatches.OnToolUsed;
        _revengeCrystalSpawner = new RevengeCrystalSpawner(_log);
        events.SceneChanged += OnRevengeSpawnerSceneChanged;
        BlueToolEffectPatches.SpawnRevengeCrystals = count => _revengeCrystalSpawner?.SpawnStaggered(count);
        _revengeWhiteDriver = new RevengeCrystalWhiteSlotDriver(
            _log,
            events,
            markedBridge.Classify,
            name => WhiteToolSystem.IsEquippedInWhiteSlot(name),
            BlueToolEffectPatches.EffectsFor,
            count => _revengeCrystalSpawner?.Spawn(count));
        _revengeWhiteDriver.Start();

        BlueToolEffectPatches.AddExtraBlueHealth = amount =>
        {
            if (amount <= 0) return;
            try
            {
                if (MarkedHealthGamePatches.IsCustomModeActive()
                    && MarkedHealthGamePatches.RedirectAddBlueHealth != null)
                {
                    // 野兽/女巫自定义模式：走标记血服务统一钳制，一次性原子加蓝。
                    MarkedHealthGamePatches.RedirectAddBlueHealth(amount);
                    return;
                }

                // 非自定义模式：走原版排队加蓝（QueuedBlueHealth + ADD QUEUED BLUE HEALTH），
                // 与 HealthFlyer 多格加蓝同一条安全路径，不重复发送 ADD BLUE HEALTH 事件。
                var gameManager = GameManager.instance;
                if (gameManager == null) return;
                for (var i = 0; i < amount; i++)
                {
                    gameManager.AddBlueHealthQueued();
                }
            }
            catch (Exception ex)
            {
                _log.LogWarning($"[BlueToolEffects] AddExtraBlueHealth failed: {ex.Message}");
            }
        };
        DeadPurseAutoRepairPatch.IsEquippedInWhiteSlot = name => WhiteToolSystem.IsEquippedInWhiteSlot(name);
        WhiteSlotToolFilterPatch.IsCompassWhiteActive = () => WhiteToolSystem.IsEquippedInWhiteSlot("Compass");

        var doMossToolHit = AccessTools.Method(typeof(HeroController), "DoMossToolHit");
        if (doMossToolHit != null)
        {
            _harmony.Patch(
                doMossToolHit,
                prefix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.DoMossToolHitPrefix)));
            _blueToolEffectMethods.Add(doMossToolHit);
        }
        else
        {
            _log.LogWarning("[BlueToolEffects] HeroController.DoMossToolHit not found; moss tool upgrades disabled.");
        }

        if (_takeDamageMethod != null)
        {
            _harmony.Patch(
                _takeDamageMethod,
                prefix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.HeroTakeDamagePrefix)));
        }
        else
        {
            _log.LogWarning("[BlueToolEffects] HeroController.TakeDamage not resolved; lava/bell white-slot effects disabled.");
        }

        var useLavaBell = AccessTools.Method(typeof(HeroController), "UseLavaBell");
        if (useLavaBell != null)
        {
            _harmony.Patch(
                useLavaBell,
                postfix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.UseLavaBellPostfix)));
            _blueToolEffectMethods.Add(useLavaBell);
        }
        else
        {
            _log.LogWarning("[BlueToolEffects] HeroController.UseLavaBell not found; lava cooldown upgrade disabled.");
        }

        var takeFrostDamage = AccessTools.Method(typeof(HeroController), "TakeFrostDamage");
        var addFrost = AccessTools.Method(typeof(HeroController), "AddFrost");
        var setFrostAmount = AccessTools.Method(typeof(HeroController), "SetFrostAmount");
        PatchBluePrefix(takeFrostDamage, nameof(BlueToolEffectPatches.TakeFrostDamagePrefix), "TakeFrostDamage");
        PatchBluePrefix(addFrost, nameof(BlueToolEffectPatches.AddFrostPrefix), "AddFrost");
        PatchBluePrefix(setFrostAmount, nameof(BlueToolEffectPatches.SetFrostAmountPrefix), "SetFrostAmount");

        var damageTagOnHit = AccessTools.Method(typeof(DamageTag), "OnHit");
        if (damageTagOnHit != null)
        {
            _harmony.Patch(
                damageTagOnHit,
                prefix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.DamageTagOnHitPrefix)));
            _blueToolEffectMethods.Add(damageTagOnHit);
        }
        else
        {
            _log.LogWarning("[BlueToolEffects] DamageTag.OnHit not found; poison damage multiplier disabled.");
        }

        var applyTagDamage = AccessTools.Method(typeof(HealthManager), "ApplyTagDamage");
        if (applyTagDamage != null)
        {
            _harmony.Patch(
                applyTagDamage,
                prefix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.HealthManagerApplyTagDamagePrefix)));
            _blueToolEffectMethods.Add(applyTagDamage);
        }
        else
        {
            _log.LogWarning("[BlueToolEffects] HealthManager.ApplyTagDamage not found; poison damage multiplier disabled.");
        }

        var addTagToStack = AccessTools.Method(typeof(TagDamageTaker), "AddDamageTagToStack");
        if (addTagToStack != null)
        {
            _harmony.Patch(
                addTagToStack,
                postfix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.TagDamageTakerAddDamageTagToStackPostfix)));
            _blueToolEffectMethods.Add(addTagToStack);
        }
        else
        {
            _log.LogWarning("[BlueToolEffects] TagDamageTaker.AddDamageTagToStack not found; poison stacking disabled.");
        }

        var slashStarting = AccessTools.Method(typeof(NailAttackBase), "OnSlashStarting");
        if (slashStarting != null)
        {
            _harmony.Patch(
                slashStarting,
                prefix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.LongneedleSlashPrefix)),
                postfix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.LongneedleSlashPostfix)));
            _blueToolEffectMethods.Add(slashStarting);
        }
        else
        {
            _log.LogWarning("[BlueToolEffects] NailAttackBase.OnSlashStarting not found; Longneedle upgrades disabled.");
        }

        var wispEquipsChanged = AccessTools.Method(typeof(HeroWispLantern), "OnEquipsChanged");
        if (wispEquipsChanged != null)
        {
            _harmony.Patch(
                wispEquipsChanged,
                postfix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.WispLanternEquipsChangedPostfix)));
            _blueToolEffectMethods.Add(wispEquipsChanged);
        }
        else
        {
            _log.LogWarning("[BlueToolEffects] HeroWispLantern.OnEquipsChanged not found; wisp cooldown upgrades disabled.");
        }

        var takeSilk = AccessTools.Method(
            typeof(HeroController),
            "TakeSilk",
            new[] { typeof(int), typeof(SilkSpool.SilkTakeSource) });
        if (takeSilk != null)
        {
            _harmony.Patch(
                takeSilk,
                prefix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.TakeSilkWispPrefix)));
            _harmony.Patch(
                takeSilk,
                prefix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.TakeSilkClawlinePrefix)));
            _blueToolEffectMethods.Add(takeSilk);
        }
        else
        {
            _log.LogWarning("[BlueToolEffects] HeroController.TakeSilk(int, SilkTakeSource) not found; wisp free-cost disabled.");
        }

        var silkSkillCost = AccessTools.PropertyGetter(typeof(PlayerData), "SilkSkillCost");
        if (silkSkillCost != null)
        {
            _harmony.Patch(
                silkSkillCost,
                postfix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.SilkSkillCostPostfix)));
            _harmony.Patch(
                silkSkillCost,
                postfix: new HarmonyMethod(typeof(ShamanSuperRageSilkCostPatch), nameof(ShamanSuperRageSilkCostPatch.Postfix)));
            _blueToolEffectMethods.Add(silkSkillCost);
        }
        else
        {
            _log.LogWarning("[BlueToolEffects] PlayerData.SilkSkillCost not found; Flea Charm upgrades disabled.");
        }

        var nailChargeTime = AccessTools.PropertyGetter(typeof(HeroController), "CurrentNailChargeTime");
        var nailChargeBeginTime = AccessTools.PropertyGetter(typeof(HeroController), "CurrentNailChargeBeginTime");
        PatchBluePostfix(nailChargeTime, nameof(BlueToolEffectPatches.NailChargeTimePostfix), "CurrentNailChargeTime");
        PatchBluePostfix(nailChargeBeginTime, nameof(BlueToolEffectPatches.NailChargeBeginTimePostfix), "CurrentNailChargeBeginTime");

        var silkGain = AccessTools.Method(typeof(HeroController), "SilkGain", new[] { typeof(HitInstance) });
        if (silkGain != null)
        {
            _harmony.Patch(
                silkGain,
                prefix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.SilkGainPrefix)));
            _blueToolEffectMethods.Add(silkGain);
        }
        else
        {
            _log.LogWarning("[BlueToolEffects] HeroController.SilkGain(HitInstance) not found; Pinstress white silk x3 disabled.");
        }

        var addSilk = AccessTools.Method(
            typeof(HeroController),
            "AddSilk",
            new[] { typeof(int), typeof(bool), typeof(SilkSpool.SilkAddSource), typeof(bool) });
        if (addSilk != null)
        {
            _harmony.Patch(
                addSilk,
                prefix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.AddSilkPrefix)));
            _blueToolEffectMethods.Add(addSilk);
        }
        else
        {
            _log.LogWarning("[BlueToolEffects] HeroController.AddSilk(int,bool,SilkAddSource,bool) not found; Pinstress white silk x3 disabled.");
        }

        var wandererCritMultiplier = AccessTools.PropertyGetter(typeof(Gameplay), "WandererCritMultiplier");
        if (wandererCritMultiplier != null)
        {
            _harmony.Patch(
                wandererCritMultiplier,
                postfix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.WandererCritMultiplierPostfix)));
            _blueToolEffectMethods.Add(wandererCritMultiplier);
        }
        else
        {
            _log.LogWarning("[BlueToolEffects] Gameplay.WandererCritMultiplier not found; Compass crit upgrades disabled.");
        }

        var zapDamageMult = AccessTools.PropertyGetter(typeof(Gameplay), "ZapDamageMult");
        if (zapDamageMult != null)
        {
            _harmony.Patch(
                zapDamageMult,
                postfix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.ZapDamageMultPostfix)));
            _blueToolEffectMethods.Add(zapDamageMult);
        }
        else
        {
            _log.LogWarning("[BlueToolEffects] Gameplay.ZapDamageMult not found; Zap Imbuement upgrades disabled.");
        }

        var throwTool = AccessTools.Method(typeof(HeroController), "ThrowTool");
        if (throwTool != null)
        {
            _harmony.Patch(
                throwTool,
                prefix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.ThrowToolPrefix)),
                postfix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.ThrowToolPostfix)));
            _blueToolEffectMethods.Add(throwTool);
        }
        else
        {
            _log.LogWarning("[BlueToolEffects] HeroController.ThrowTool not found; Quick Sling upgrades disabled.");
        }

        var throwToolEnd = AccessTools.Method(typeof(HeroController), "ThrowToolEnd");
        if (throwToolEnd != null)
        {
            _harmony.Patch(
                throwToolEnd,
                postfix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.ThrowToolEndPostfix)));
            _blueToolEffectMethods.Add(throwToolEnd);
        }
        else
        {
            _log.LogWarning("[BlueToolEffects] HeroController.ThrowToolEnd not found; white-extra pending state may linger.");
        }

        var activateQuickening = AccessTools.Method(typeof(HeroController), "ActivateQuickening");
        if (activateQuickening != null)
        {
            _harmony.Patch(
                activateQuickening,
                postfix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.ActivateQuickeningPostfix)));
            _blueToolEffectMethods.Add(activateQuickening);
        }
        else
        {
            _log.LogWarning("[BlueToolEffects] HeroController.ActivateQuickening not found; Flea Brew duration multiplier disabled.");
        }

        var nailImbuementSetElement = AccessTools.Method(typeof(HeroNailImbuement), "SetElement");
        if (nailImbuementSetElement != null)
        {
            _harmony.Patch(
                nailImbuementSetElement,
                postfix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.NailImbuementSetElementPostfix)));
            _blueToolEffectMethods.Add(nailImbuementSetElement);
        }
        else
        {
            _log.LogWarning("[BlueToolEffects] HeroNailImbuement.SetElement not found; Flintstone duration multiplier disabled.");
        }

        PatchBluePrefix(
            AccessTools.Method(typeof(HeroController), "AddToMaggotCharmTimer"),
            nameof(BlueToolEffectPatches.AddToMaggotCharmTimerPrefix),
            "AddToMaggotCharmTimer");
        PatchBluePrefix(
            AccessTools.Method(typeof(HeroController), "DidMaggotCharmHit"),
            nameof(BlueToolEffectPatches.DidMaggotCharmHitPrefix),
            "DidMaggotCharmHit");

        _maggotHealRepair = _ =>
        {
            if (BlueToolEffectPatches.IsMaggotRepairOnHealActive())
            {
                BlueToolEffectPatches.ResetMaggotCharmNow();
            }
        };
        _maggotKillRepair = _ =>
        {
            if (BlueToolEffectPatches.IsMaggotRepairOnKillActive())
            {
                BlueToolEffectPatches.ResetMaggotCharmNow();
            }
        };
        events.HealResolved += _maggotHealRepair;
        events.EnemyKilled += _maggotKillRepair;

        _hitMethod = AccessTools.Method(typeof(HealthManager), "Hit", new[] { typeof(HitInstance) });
        if (_hitMethod != null)
        {
            _harmony.Patch(
                _hitMethod,
                prefix: new HarmonyMethod(typeof(ToolUpgradePatches), nameof(ToolUpgradePatches.HitDamagePrefix)));
        }
        else
        {
            _log.LogWarning("[ToolUpgrade] HealthManager.Hit not found; tool damage multiplier disabled.");
        }

        _toolStorageMethod = AccessTools.Method(typeof(ToolItemManager), "GetToolStorageAmount");
        if (_toolStorageMethod != null)
        {
            _harmony.Patch(
                _toolStorageMethod,
                postfix: new HarmonyMethod(typeof(ToolUpgradePatches), nameof(ToolUpgradePatches.GetToolStorageAmountPostfix)));
            _harmony.Patch(
                _toolStorageMethod,
                postfix: new HarmonyMethod(typeof(BlueToolEffectPatches), nameof(BlueToolEffectPatches.ShellSatchelStoragePostfix)));
        }
        else
        {
            _log.LogWarning("[ToolUpgrade] ToolItemManager.GetToolStorageAmount not found; tool ammo multiplier disabled.");
        }

        _replenishMultGetter = AccessTools.PropertyGetter(typeof(ToolItem), "ReplenishUsageMultiplier");
        if (_replenishMultGetter != null)
        {
            _harmony.Patch(
                _replenishMultGetter,
                postfix: new HarmonyMethod(typeof(ToolUpgradePatches), nameof(ToolUpgradePatches.ReplenishUsageMultiplierPostfix)));
        }
        else
        {
            _log.LogWarning("[ToolUpgrade] ToolItem.ReplenishUsageMultiplier not found; tool cost multiplier disabled.");
        }

        foreach (var usageType in new[]
        {
            typeof(ToolItemBasic),
            typeof(ToolItemLerpStates),
            typeof(ToolItemStates),
            typeof(ToolItemToggleState),
        })
        {
            var getter = AccessTools.PropertyGetter(usageType, "Usage");
            if (getter == null || getter.DeclaringType != usageType)
            {
                _log.LogWarning(
                    $"[ToolUpgrade] {usageType.Name}.Usage getter not resolved; cooldown multiplier may be incomplete for this tool type.");
                continue;
            }
            _toolUsageGetters.Add(getter);
            _harmony.Patch(
                getter,
                postfix: new HarmonyMethod(typeof(ToolUpgradePatches), nameof(ToolUpgradePatches.UsageCooldownPostfix)));
        }

        _reportToolUsedMethod = AccessTools.Method(typeof(ToolItemManager), "ReportBoundAttackToolUsed");
        if (_reportToolUsedMethod != null)
        {
            _harmony.Patch(
                _reportToolUsedMethod,
                postfix: new HarmonyMethod(typeof(ToolUpgradePatches), nameof(ToolUpgradePatches.ReportBoundAttackToolUsedPostfix)));
        }
        else
        {
            _log.LogWarning("[ToolUpgrade] ToolItemManager.ReportBoundAttackToolUsed not found; tool use event disabled.");
        }

        ArchitectToolRepairPatch.Configure(_log);
        _replenishToolsMethod = AccessTools.Method(typeof(ToolItemManager), "TryReplenishTools");
        if (_replenishToolsMethod != null)
        {
            _harmony.Patch(
                _replenishToolsMethod,
                postfix: new HarmonyMethod(typeof(ArchitectToolRepairPatch), nameof(ArchitectToolRepairPatch.Postfix)));
        }
        else
        {
            _log.LogWarning("[ArchitectToolRepair] ToolItemManager.TryReplenishTools not found; cross-crest tool repair disabled.");
        }

        _crestQuickSwitch = CrestQuickSwitchIntegration.Install(_log, _config, _harmony);

        // Actual patch classes should be applied only after resolver diagnostics pass.
        resolver.WriteReport();
        _log.LogInfo("CrestsEvolve architecture runtime started.");
    }

    public void Dispose()
    {
        if (_events != null)
        {
            _events.BindCompleted -= ReaperSilkBundleAutoCollect.NotifyBindCompleted;
            if (_markedBridge != null) _events.BindCompleted -= _markedBridge.NotifyBindCompleted;
            _events.ToolUsed -= BlueToolEffectPatches.OnToolUsed;
        }
        BlueToolEffectPatches.AddExtraBlueHealth = null;
        BlueToolEffectPatches.SpawnRevengeCrystals = null;
        _revengeWhiteDriver?.Dispose();
        _revengeWhiteDriver = null;
        if (_events != null) _events.SceneChanged -= OnRevengeSpawnerSceneChanged;
        _revengeCrystalSpawner = null;
        if (_markedHealth != null) _markedHealth.Changed -= OnMarkedHealthChanged;
        _markedFeature?.Dispose();
        if (_events != null)
        {
            _events.CrestChanged -= OnMarkedTintCrestChanged;
            _events.SceneChanged -= OnMarkedTintSceneChanged;
        }
        if (_blueHealthMarkActiveMethod != null)
        {
            _harmony.Unpatch(_blueHealthMarkActiveMethod, HarmonyPatchType.Postfix, _harmony.Id);
        }
        if (_blueHealthCheckPoisonMethod != null)
        {
            _harmony.Unpatch(_blueHealthCheckPoisonMethod, HarmonyPatchType.Postfix, _harmony.Id);
        }
        if (_setPoisonTintOverrideMethod != null)
        {
            _harmony.Unpatch(_setPoisonTintOverrideMethod, HarmonyPatchType.Postfix, _harmony.Id);
        }
        BlueHealthTintBridge.CurrentCrestId = null;
        MarkedHealthGamePatches.IsCustomModeActive = () => false;
        MarkedHealthGamePatches.RedirectAddBlueHealth = null;
        MarkedHealthGamePatches.CurrentCap = null;
        MarkedHealthGamePatches.OnBlueHealthDiscardedAtCap = null;
        MarkedHealthGamePatches.Diagnostic = null;
        if (_getConstantsValueOnEnterMethod != null)
        {
            _harmony.Unpatch(_getConstantsValueOnEnterMethod, HarmonyPatchType.Prefix, _harmony.Id);
        }
        if (_addBlueHealthQueuedMethod != null)
        {
            _harmony.Unpatch(_addBlueHealthQueuedMethod, HarmonyPatchType.Prefix, _harmony.Id);
        }
        if (_queueLifeBloodStateQuickMethod != null)
        {
            _harmony.Unpatch(_queueLifeBloodStateQuickMethod, HarmonyPatchType.Prefix, _harmony.Id);
        }
        if (_enterLifebloodStateQuickMethod != null)
        {
            _harmony.Unpatch(_enterLifebloodStateQuickMethod, HarmonyPatchType.Prefix, _harmony.Id);
        }
        if (_hitMaxBlueHealthMethod != null)
        {
            _harmony.Unpatch(_hitMaxBlueHealthMethod, HarmonyPatchType.Prefix, _harmony.Id);
        }
        if (_trySetCorrectFacingMethod != null)
        {
            _harmony.Unpatch(_trySetCorrectFacingMethod, HarmonyPatchType.Postfix, _harmony.Id);
        }
        if (_skillSignalGo != null) GameObject.Destroy(_skillSignalGo);
        if (_rageInputGo != null) GameObject.Destroy(_rageInputGo);
        if (_tickRunnerGo != null) GameObject.Destroy(_tickRunnerGo);
        if (_toolEquipBridgeGo != null) GameObject.Destroy(_toolEquipBridgeGo);
        if (_witchRageGo != null) GameObject.Destroy(_witchRageGo);
        _harmony.Unpatch(
            AccessTools.Method(typeof(BindOrbHudFrame), "Awake"),
            HarmonyPatchType.Postfix,
            _harmony.Id);
        _harmony.Unpatch(
            AccessTools.Method(typeof(NailAttackBase), "OnSlashStarting"),
            HarmonyPatchType.Postfix,
            _harmony.Id);
        _harmony.Unpatch(
            AccessTools.Method(typeof(ToolItemManager), "Awake"),
            HarmonyPatchType.Postfix,
            _harmony.Id);
        _harmony.Unpatch(
            AccessTools.Method(typeof(HeroController), "ResetHunterUpgCrestState"),
            HarmonyPatchType.Prefix,
            _harmony.Id);
        var luckyGetter = AccessTools.PropertyGetter(typeof(HeroController), nameof(HeroController.IsWandererLucky));
        if (luckyGetter != null)
        {
            _harmony.Unpatch(luckyGetter, HarmonyPatchType.Postfix, _harmony.Id);
        }
        var nailParryMethod = AccessTools.Method(typeof(HeroController), nameof(HeroController.NailParry));
        if (nailParryMethod != null)
        {
            _harmony.Unpatch(nailParryMethod, HarmonyPatchType.Postfix, _harmony.Id);
        }
        foreach (var getter in new[]
        {
            AccessTools.PropertyGetter(typeof(HeroControllerConfig), "AttackDuration"),
            AccessTools.PropertyGetter(typeof(HeroControllerConfig), "AttackRecoveryTime"),
            AccessTools.PropertyGetter(typeof(HeroControllerConfig), "AttackCooldownTime"),
            AccessTools.PropertyGetter(typeof(HeroControllerConfig), "QuickAttackCooldownTime"),
            AccessTools.PropertyGetter(typeof(HeroController), "CurrentNailChargeTime"),
            AccessTools.PropertyGetter(typeof(HeroController), "CurrentNailChargeBeginTime"),
        })
        {
            if (getter != null)
            {
                _harmony.Unpatch(getter, HarmonyPatchType.Postfix, _harmony.Id);
            }
        }
        if (_reaperPayoutMethod != null)
        {
            _harmony.Unpatch(_reaperPayoutMethod, HarmonyPatchType.Prefix, _harmony.Id);
            _harmony.Unpatch(_reaperPayoutMethod, HarmonyPatchType.Finalizer, _harmony.Id);
        }
        if (_hitMethod != null)
        {
            _harmony.Unpatch(_hitMethod, HarmonyPatchType.Prefix, _harmony.Id);
            _harmony.Unpatch(_hitMethod, HarmonyPatchType.Postfix, _harmony.Id);
        }
        if (_damageEnemiesDoDamageMethod != null)
        {
            _harmony.Unpatch(_damageEnemiesDoDamageMethod, HarmonyPatchType.Prefix, _harmony.Id);
            _harmony.Unpatch(_damageEnemiesDoDamageMethod, HarmonyPatchType.Postfix, _harmony.Id);
            _harmony.Unpatch(_damageEnemiesDoDamageMethod, HarmonyPatchType.Finalizer, _harmony.Id);
        }
        if (_slashStartingMethod != null)
        {
            _harmony.Unpatch(_slashStartingMethod, HarmonyPatchType.Postfix, _harmony.Id);
        }
        if (_nailParryMethod != null)
        {
            _harmony.Unpatch(_nailParryMethod, HarmonyPatchType.Postfix, _harmony.Id);
        }
        if (_slotTypeGetter != null)
        {
            _harmony.Unpatch(_slotTypeGetter, HarmonyPatchType.Postfix, _harmony.Id);
        }
        if (_crestHasSlotMethod != null)
        {
            _harmony.Unpatch(_crestHasSlotMethod, HarmonyPatchType.Postfix, _harmony.Id);
        }
        if (_startSelectionMethod != null)
        {
            _harmony.Unpatch(_startSelectionMethod, HarmonyPatchType.Prefix, _harmony.Id);
        }
        if (_endSelectionMethod != null)
        {
            _harmony.Unpatch(_endSelectionMethod, HarmonyPatchType.Prefix, _harmony.Id);
        }
        if (_slotSetEquippedMethod != null)
        {
            _harmony.Unpatch(_slotSetEquippedMethod, HarmonyPatchType.Postfix, _harmony.Id);
        }
        if (_placeToolMethod != null)
        {
            _harmony.Unpatch(_placeToolMethod, HarmonyPatchType.Prefix, _harmony.Id);
        }
        if (_isSlotInvalidMethod != null)
        {
            _harmony.Unpatch(_isSlotInvalidMethod, HarmonyPatchType.Postfix, _harmony.Id);
        }
        if (_refreshToolsMethod != null)
        {
            _harmony.Unpatch(_refreshToolsMethod, HarmonyPatchType.Postfix, _harmony.Id);
        }
        if (_toolUpdateEquippedDisplayMethod != null)
        {
            _harmony.Unpatch(_toolUpdateEquippedDisplayMethod, HarmonyPatchType.Postfix, _harmony.Id);
        }
        if (_inventorySetCurrentCrestMethod != null)
        {
            _harmony.Unpatch(_inventorySetCurrentCrestMethod, HarmonyPatchType.Postfix, _harmony.Id);
        }
        if (_inventoryGetEquippedForSlotsMethod != null)
        {
            _harmony.Unpatch(_inventoryGetEquippedForSlotsMethod, HarmonyPatchType.Postfix, _harmony.Id);
        }
        ToolEquipsDiagnostics.Enabled = false;
        if (_setEquippedCrestMethod != null)
        {
            _harmony.Unpatch(_setEquippedCrestMethod, HarmonyPatchType.Prefix, _harmony.Id);
        }
        if (_languageGetMethod != null)
        {
            _harmony.Unpatch(_languageGetMethod, HarmonyPatchType.Prefix, _harmony.Id);
        }
        if (_takeSilkMethod != null)
        {
            _harmony.Unpatch(_takeSilkMethod, HarmonyPatchType.Prefix, _harmony.Id);
        }
        if (_dashMethod != null)
        {
            _harmony.Unpatch(_dashMethod, HarmonyPatchType.Postfix, _harmony.Id);
        }
        if (_bindCompletedMethod != null)
        {
            _harmony.Unpatch(_bindCompletedMethod, HarmonyPatchType.Postfix, _harmony.Id);
        }
        if (_takeDamageMethod != null)
        {
            _harmony.Unpatch(_takeDamageMethod, HarmonyPatchType.Prefix, _harmony.Id);
            _harmony.Unpatch(_takeDamageMethod, HarmonyPatchType.Postfix, _harmony.Id);
        }
        if (_playerTakeHealthMethod != null)
        {
            _harmony.Unpatch(_playerTakeHealthMethod, HarmonyPatchType.Prefix, _harmony.Id);
            _harmony.Unpatch(_playerTakeHealthMethod, HarmonyPatchType.Postfix, _harmony.Id);
        }
        if (_reserveBindSetter != null)
        {
            _harmony.Unpatch(_reserveBindSetter, HarmonyPatchType.Prefix, _harmony.Id);
            _harmony.Unpatch(_reserveBindSetter, HarmonyPatchType.Postfix, _harmony.Id);
        }
        if (_downspikeStartMethod != null)
        {
            _harmony.Unpatch(_downspikeStartMethod, HarmonyPatchType.Postfix, _harmony.Id);
        }
        if (_playMakerStartMethod != null)
        {
            _harmony.Unpatch(_playMakerStartMethod, HarmonyPatchType.Postfix, _harmony.Id);
        }
        if (_bindOrbPlayFrameAnimMethod != null)
        {
            _harmony.Unpatch(_bindOrbPlayFrameAnimMethod, HarmonyPatchType.Prefix, _harmony.Id);
            _bindOrbPlayFrameAnimMethod = null;
        }
        var objectPoolAdd = AccessTools.Method(typeof(ObjectPool), "AddSpawnedObject");
        if (objectPoolAdd != null)
        {
            _harmony.Unpatch(objectPoolAdd, HarmonyPatchType.Postfix, _harmony.Id);
        }
        WandererPassiveBridge.IsActive = () => false;
        WandererPassiveBridge.LayerCount = () => 0;
        ReaperPassiveBridge.IsDropRateOverrideActive = () => false;
        ReaperPassiveBridge.SubBladeChargedAttacksRemaining = () => 0;
        ReaperPassiveBridge.IsAutoCollectEnabled = () => false;
        ReaperFireBladeBridge.Layers = () => 0;
        ReaperFireBladeBridge.DamageMultiplier = () => 1.0;
        BeastPassiveBridge.IsEnhancementActive = () => false;
        BeastPassiveBridge.IsDamageProtectActive = () => false;
        BeastPassiveBridge.IsPredatorCharged = () => false;
        BeastPassiveBridge.AcquireChargeSlashInvulnerability = null;
        ArchitectPassiveBridge.IsToolRepairActive = () => false;
        WitchPassiveBridge.IsGraspCharged = () => false;
        WitchPassiveBridge.GraspLayers = () => 0;
        WitchPassiveBridge.IsBindChainActive = () => false;
        WitchPassiveBridge.AcquireDashInvulnerability = null;
        HunterRageDamagePatch.IsActive = () => false;
        HunterRageDamagePatch.FlatDamageBonus = () => 0;
        AttackStartedSignalPatch.AttackStarted = null;
        ParrySignalPatch.Parried = null;
        DashSignalPatch.DashStarted = null;
        WhiteSlotToolFilterPatch.WhiteType = null;
        WhiteUniversalSlotSync.WhiteType = null;
        WhiteToolTextPatch.Configure();
        ReaperSilkDropProbabilityPatch.Enabled = false;
        ReaperSilkBundleAutoCollect.Enabled = false;
        BeastRageBindFsmPatch.Enabled = false;
        if (_toolStorageMethod != null)
        {
            _harmony.Unpatch(_toolStorageMethod, HarmonyPatchType.Postfix, _harmony.Id);
        }
        if (_replenishMultGetter != null)
        {
            _harmony.Unpatch(_replenishMultGetter, HarmonyPatchType.Postfix, _harmony.Id);
        }
        foreach (var getter in _toolUsageGetters)
        {
            _harmony.Unpatch(getter, HarmonyPatchType.Postfix, _harmony.Id);
        }
        _toolUsageGetters.Clear();
        if (_reportToolUsedMethod != null)
        {
            _harmony.Unpatch(_reportToolUsedMethod, HarmonyPatchType.Postfix, _harmony.Id);
        }
        if (_replenishToolsMethod != null)
        {
            _harmony.Unpatch(_replenishToolsMethod, HarmonyPatchType.Postfix, _harmony.Id);
        }
        foreach (var method in _blueToolEffectMethods)
        {
            _harmony.Unpatch(method, HarmonyPatchType.Prefix, _harmony.Id);
            _harmony.Unpatch(method, HarmonyPatchType.Postfix, _harmony.Id);
        }
        _blueToolEffectMethods.Clear();
        BlueToolEffectPatches.GetLevel = null;
        BlueToolEffectPatches.IsEquippedInWhiteSlot = null;
        BlueToolEffectPatches.ResetInvincibility();
        DeadPurseAutoRepairPatch.IsEquippedInWhiteSlot = null;
        WhiteSlotToolFilterPatch.IsCompassWhiteActive = null;
        ToolUpgradePatches.Resolve = null;
        ToolUpgradePatches.ToolUsed = null;
        if (_maggotHealRepair != null && _events != null) _events.HealResolved -= _maggotHealRepair;
        if (_maggotKillRepair != null && _events != null) _events.EnemyKilled -= _maggotKillRepair;
        _maggotHealRepair = null;
        _maggotKillRepair = null;
        if (_events != null)
        {
            _events.ToolEquipsChanged -= OnMultibindRefresh;
            _events.CrestChanged -= OnMultibindRefresh;
            _events.SceneChanged -= OnMultibindRefresh;
        }
        MultibindFsmPatch.RestoreAll();
        MultibindFsmPatch.GetLevel = null;
        MultibindFsmPatch.IsEquippedInWhiteSlot = null;
        MultibindFsmPatch.IsEquipped = null;
        QuickbindFsmPatch.RestoreAll();
        QuickbindFsmPatch.GetLevel = null;
        QuickbindFsmPatch.IsEquippedInWhiteSlot = null;
        QuickbindFsmPatch.IsEquipped = null;
        SprintmasterFsmPatch.RestoreAll();
        SprintmasterFsmPatch.GetLevel = null;
        SprintmasterFsmPatch.IsEquipped = null;
        ScuttleBindMovePatch.RestoreAll();
        ScuttleBindMovePatch.IsEquippedInWhiteSlot = null;
        MagnetiteDiceMagnetPatch.GetLevel = null;
        MagnetiteDiceMagnetPatch.IsEquippedInWhiteSlot = null;
        _toolUpgradeFeature?.Dispose();
        _crestQuickSwitch?.Dispose();
        _eventPatches?.Dispose();
        _rage?.Dispose();
        _reaperRageDriver?.Dispose();
        _reaperRageDriver = null;
        _beastRageDriver?.Dispose();
        _beastRageDriver = null;
        _runtime?.Dispose();
        _statusProjector?.Dispose();
        _statusIcons?.Dispose();
        _whiteCharmLevels?.Dispose();
        _whiteCharmLevels = null;
        _hunterToolLevelProjection?.Dispose();
        _hunterToolLevelProjection = null;
        _hunterState?.SetFocusActive(false, 0);
        _hunterState = null;
        WandererRageBridge.IsActive = () => false;
        WandererRageBridge.DamageMultiplier = () => 1.0;
        BeastRageBridge.IsHealBlocked = () => false;
        BeastRageBridge.SetHealBlocked = _ => { };
        BeastRageBridge.SetRageActive = () => { };
        WitchRageBridge.IsActive = () => false;
        WitchRageBridge.DashDamageMultiplier = () => 1.0;
        WitchRageBridge.DashSilkPerHit = () => 0;
        WitchRageBridge.BindDamageMultiplier = () => 1.5;
        WitchRageBridge.BindRangeMultiplier = () => 1.5;
        WitchRageBridge.SawbladeCritChance = () => 0.0;
        WitchRageBridge.SawbladeToolId = () => "Brolly Spike";
        ArchitectRageBridge.IsActive = () => false;
        ArchitectRageBridge.ToolDamageMultiplier = () => 1.75;
        ArchitectRageBridge.IsSuperRageActive = () => false;
        ArchitectRageBridge.ToolSilkPerHit = () => 0;
        ShamanRageBridge.IsActive = () => false;
        ShamanRageBridge.CritChance = () => 0.1;
        ShamanRageBridge.WaveSilkPerHit = () => 1;
        ShamanRageBridge.IsSuperRageActive = () => false;
        WandererSuperRageBridge.IsActive = () => false;
        WandererSuperRageBridge.BonusCount = () => 0;
        WandererSuperRageBridge.CritPerBonus = () => 0.02;
        ReaperSuperRageBridge.IsActive = () => false;
        ReaperSuperRageBridge.ExplosionDamageMultiplier = () => 1.0;
        ReaperSuperRageBridge.ExplosionRadius = () => 3f;
        ReaperSuperRageBridge.SpawnExplosionAt = (_, _, _) => false;
        RageToolBridge.IsActive = () => false;
        FracturedMaskBridge.IsEquipped = () => false;
        FracturedMaskBridge.TryRepair = () => false;
        ReserveBindBridge.IsEquipped = () => false;
        ReserveBindBridge.TryRestore = () => false;
        ReserveBindBridge.TryRepairTool = null;
        _fracturedMask?.Dispose();
        _fracturedMask = null;
        _reserveBind?.Dispose();
        _reserveBind = null;
        _statusLedger = null;
        _wandererEnhancement?.Dispose();
        _wandererEnhancement = null;
        _game?.Dispose();
    }

    private void PatchBluePrefix(MethodBase? method, string patchMethodName, string featureName)
    {
        PatchBluePrefix(method, typeof(BlueToolEffectPatches), patchMethodName, featureName);
    }

    private void PatchBluePrefix(MethodBase? method, Type patchType, string patchMethodName, string featureName)
    {
        if (method == null)
        {
            _log.LogWarning($"[BlueToolEffects] {featureName} not found; related effect disabled.");
            return;
        }
        try
        {
            _harmony.Patch(method, prefix: new HarmonyMethod(patchType, patchMethodName));
            _blueToolEffectMethods.Add(method);
        }
        catch (Exception ex)
        {
            _log.LogWarning(
                $"[BlueToolEffects] {featureName} patch failed ({ex.GetType().Name}: {ex.Message}); related effect disabled.");
        }
    }

    private void PatchBluePostfix(MethodBase? method, string patchMethodName, string featureName)
    {
        PatchBluePostfix(method, typeof(BlueToolEffectPatches), patchMethodName, featureName);
    }

    private void PatchBluePostfix(MethodBase? method, Type patchType, string patchMethodName, string featureName)
    {
        if (method == null)
        {
            _log.LogWarning($"[BlueToolEffects] {featureName} not found; related effect disabled.");
            return;
        }
        try
        {
            _harmony.Patch(method, postfix: new HarmonyMethod(patchType, patchMethodName));
            _blueToolEffectMethods.Add(method);
        }
        catch (Exception ex)
        {
            _log.LogWarning(
                $"[BlueToolEffects] {featureName} patch failed ({ex.GetType().Name}: {ex.Message}); related effect disabled.");
        }
    }

    private void OnMultibindRefresh() => OnBindFsmRefresh();
    private void OnMultibindRefresh(CrestChangedEvent e) => OnBindFsmRefresh();
    private void OnMultibindRefresh(string scene) => OnBindFsmRefresh();
    private void OnRevengeSpawnerSceneChanged(string scene) => _revengeCrystalSpawner?.OnSceneChanged();
    private static void OnBindFsmRefresh()
    {
        MultibindFsmPatch.RefreshAll();
        QuickbindFsmPatch.RefreshAll();
        SprintmasterFsmPatch.RefreshAll();
        ScuttleBindMovePatch.RefreshAll();
    }

    private void OnMarkedHealthChanged()
    {
        _runtime?.RefreshProjection();
    }

    private void OnMarkedTintCrestChanged(CrestChangedEvent e) => BlueHealthTintBridge.RefreshAll();

    private void OnMarkedTintSceneChanged(string scene) => BlueHealthTintBridge.RefreshAll();

}
