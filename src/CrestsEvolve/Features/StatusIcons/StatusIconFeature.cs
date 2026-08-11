using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Logging;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Passives;
using CrestsEvolve.Features.Rage;
using CrestsEvolve.Features.Tools;
using CrestsEvolve.GameInterop;

namespace CrestsEvolve.Features.StatusIcons;

/// <summary>
/// HUD 状态图标装配：亡怒、黄/蓝工具佩戴图标、被动图标显隐；
/// 7 个纹章被动效果由 <see cref="PassiveEffects"/> 管理。
/// </summary>
public sealed class StatusIconFeature : IDisposable
{
    private readonly ManualLogSource _log;
    private readonly StatusIconLedger _ledger;
    private readonly bool _enabled;
    private readonly RageStatusDriver _rage;
    private readonly CrestPassiveIconDriver _crestPassive;
    private readonly ToolEquipIconDriver _toolEquip;
    private readonly PassiveEffects _passives;
    private bool _started;

    public StatusIconFeature(
        ManualLogSource log,
        GameEventHub events,
        IGameApi game,
        StatusIconLedger ledger,
        StatusIconOptions options,
        PassiveEffects passives,
        Func<string, bool> isToolEquipped,
        Func<bool> isPassiveToolEquipped,
        Func<string, bool>? isEquippedInWhiteSlot,
        ToolLevelService toolLevels,
        ToolExclusiveCrests toolExclusiveCrests,
        RageFeature rage)
    {
        _log = log;
        _ledger = ledger;
        _enabled = options.Enabled;
        _passives = passives;

        _rage = new RageStatusDriver(rage, ledger);
        _crestPassive = new CrestPassiveIconDriver(
            events,
            ledger,
            passives.BuildCrestIconTargets(),
            () => game.CurrentCrestId,
            isPassiveToolEquipped);
        _toolEquip = new ToolEquipIconDriver(
            log, events, ledger, isToolEquipped, isEquippedInWhiteSlot, toolLevels, toolExclusiveCrests,
            () => game.CurrentCrestId);
    }

    public ToolEquipIconDriver ToolEquipDriver => _toolEquip;

    public void Start(string currentCrestId)
    {
        if (_started) return;
        if (!_enabled)
        {
            _log.LogInfo("[StatusIcons] master switch disabled; HUD icons and passive gameplay remain off.");
            return;
        }
        _started = true;
        _rage.Start();
        _crestPassive.Start(currentCrestId);
        _toolEquip.Start();
        _passives.Start(currentCrestId);
        _log.LogInfo("[StatusIcons] feature started.");
    }

    public void Tick(float deltaSeconds) => _passives.Tick(deltaSeconds);

    public void Dispose()
    {
        _rage.Dispose();
        _crestPassive.Dispose();
        _toolEquip.Dispose();
        _passives.Dispose();
    }

    /// <summary>
    /// 总开关判定（纯函数）：UI.StatusIcons.Enabled=false 时整个 HUD 图标系统与被动玩法关闭。
    /// </summary>
    public static bool ShouldStart(StatusIconOptions? options) => options?.Enabled == true;

    /// <summary>
    /// 图标注册唯一入口：装配前（驱动/StatusIconTimer 构造前）调用。
    /// passives 总开关关闭时只注册亡怒与工具图标（保持原“关闭即原版”语义）。
    /// </summary>
    public static void RegisterAllIcons(
        StatusIconLedger ledger,
        StatusIconOptions options,
        PassiveEffectOptions passiveOptions)
    {
        if (ledger == null) throw new ArgumentNullException(nameof(ledger));
        if (options == null) throw new ArgumentNullException(nameof(options));
        if (passiveOptions == null) throw new ArgumentNullException(nameof(passiveOptions));

        if (passiveOptions.Enabled)
        {
            foreach (var def in StatusIconDefaults.All)
            {
                if (def.Key == "rage.fury") continue;
                ledger.Register(new StatusIconDefinition(def.Key, def.Owner, options.GetIcon(def.Key).Max));
            }
        }

        ledger.Register(new StatusIconDefinition("rage.fury", "rage", options.GetIcon("rage.fury").Max));
        ledger.Register(new StatusIconDefinition(
            "hunter.super-rage",
            "rage-plus",
            options.GetIcon("hunter.super-rage").Max));
        ledger.Register(new StatusIconDefinition(
            "wanderer.super-rage",
            "rage-plus",
            options.GetIcon("wanderer.super-rage").Max));
        foreach (var tool in StatusIconDefaults.ToolIcons)
        {
            var key = StatusIconDefaults.ToolKey(tool.ToolName);
            ledger.Register(new StatusIconDefinition(key, "tool-equip", options.GetIcon(key).Max));
        }
    }
}
