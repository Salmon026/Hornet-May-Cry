using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Events;

namespace CrestsEvolve.Features.Rage;

/// <summary>
/// 野兽普通亡怒副作用：
/// - 进入时锁定狂暴命中回血并激活原版 Warrior 狂暴（直接写状态，不走 Bind FSM 特效）；
/// - 锁血期间若原版狂暴自然到期则重新激活；
/// - 玩家按治疗（HealRequested/BindCompleted）解锁回血，随后由原版 Bind 自然进入可回血强化。
/// </summary>
public sealed class BeastRageDriver : IDisposable
{
    private readonly ManualLogSource _log;
    private readonly GameEventHub _events;
    private readonly Func<bool> _isBeastRageActive;
    private readonly Func<bool> _isVanillaRageActive;
    private readonly Func<bool> _isSuperRageActive;
    private readonly Action _activateRage;
    private readonly Action<bool> _setHealBlocked;
    private bool _started;
    private bool _healBlocked;

    public BeastRageDriver(
        ManualLogSource log,
        GameEventHub events,
        Func<bool> isBeastRageActive,
        Func<bool> isVanillaRageActive,
        Func<bool> isSuperRageActive,
        Action activateRage,
        Action<bool> setHealBlocked)
    {
        _log = log ?? throw new ArgumentNullException(nameof(log));
        _events = events ?? throw new ArgumentNullException(nameof(events));
        _isBeastRageActive = isBeastRageActive ?? throw new ArgumentNullException(nameof(isBeastRageActive));
        _isVanillaRageActive = isVanillaRageActive ?? throw new ArgumentNullException(nameof(isVanillaRageActive));
        _isSuperRageActive = isSuperRageActive ?? throw new ArgumentNullException(nameof(isSuperRageActive));
        _activateRage = activateRage ?? throw new ArgumentNullException(nameof(activateRage));
        _setHealBlocked = setHealBlocked ?? throw new ArgumentNullException(nameof(setHealBlocked));
    }

    public bool IsHealBlocked => _healBlocked;

    public void Start()
    {
        if (_started) return;
        _started = true;
        _events.HealRequested += OnHealRequested;
        _events.BindCompleted += OnBindCompleted;
    }

    public void Tick()
    {
        var active = _isBeastRageActive();
        if (active)
        {
            if (!_healBlocked)
            {
                _healBlocked = true;
                _setHealBlocked(true);
                _activateRage();
                _log.LogDebug("[BeastRage] heal locked; vanilla rage activated.");
            }
            if (_healBlocked && !_isVanillaRageActive())
            {
                _activateRage();
            }
        }
        else if (_healBlocked)
        {
            _healBlocked = false;
            _setHealBlocked(false);
            _log.LogDebug("[BeastRage] heal unlocked (rage exited).");
        }
    }

    public void Dispose()
    {
        if (!_started) return;
        _started = false;
        _events.HealRequested -= OnHealRequested;
        _events.BindCompleted -= OnBindCompleted;
        _healBlocked = false;
        _setHealBlocked(false);
    }

    private void OnHealRequested(HealEvent e)
    {
        if (!_isBeastRageActive() || !_healBlocked || _isSuperRageActive()) return;
        _healBlocked = false;
        _setHealBlocked(false);
        _log.LogInfo("[BeastRage] heal pressed; unlocked vanilla healable rage.");
    }

    private void OnBindCompleted()
    {
        if (!_isBeastRageActive() || !_healBlocked || _isSuperRageActive()) return;
        _healBlocked = false;
        _setHealBlocked(false);
        _log.LogInfo("[BeastRage] bind completed; unlocked vanilla healable rage.");
    }
}
