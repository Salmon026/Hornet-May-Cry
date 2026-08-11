using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Time;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Passives;

namespace CrestsEvolve.Features.StatusIcons;

public enum CycleClearOn
{
    None,
    OnAttack,
    OnSkillHit,
    OnAnyDamage
}

/// <summary>
/// 女巫/建筑师/萨满循环计时：10 秒正计时每秒 +1，满值保持，满足清除条件时归零重来。
/// </summary>
public sealed class CrestCycleDriver : IDisposable
{
    private readonly ManualLogSource _log;
    private readonly GameEventHub _events;
    private readonly StatusIconTimer _timer;
    private readonly string _crestId;
    private readonly CycleClearOn _clearOn;

    public CrestCycleDriver(
        ManualLogSource log,
        GameEventHub events,
        StatusIconTimer timer,
        string crestId,
        CycleClearOn clearOn)
    {
        _log = log;
        _events = events;
        _crestId = crestId;
        _clearOn = clearOn;
        _timer = timer;
    }

    public void Start()
    {
        _events.AttackResolved += OnAttack;
    }

    public void Dispose()
    {
        _events.AttackResolved -= OnAttack;
    }

    public void Tick(double deltaSeconds)
    {
        if (PassiveEffects.PassivesActive) _timer.Tick(deltaSeconds);
    }

    private void OnAttack(AttackEvent e)
    {
        if (!PassiveEffects.PassivesActive) return;
        if (e.IsAdditionalDamage) return;

        var shouldClear = _clearOn switch
        {
            CycleClearOn.OnAttack => true,
            CycleClearOn.OnSkillHit => e.Kind == AttackKind.Skill,
            CycleClearOn.OnAnyDamage => true,
            _ => false,
        };
        if (!shouldClear) return;

        _timer.Consume();
        _log.LogDebug($"[StatusIcons] {_crestId} cycle cleared.");
    }
}
