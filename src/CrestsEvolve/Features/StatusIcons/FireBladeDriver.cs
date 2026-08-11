using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Input;
using CrestsEvolve.Core.Time;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Passives;

namespace CrestsEvolve.Features.StatusIcons;

/// <summary>
/// 火刀（燧石板第二形态，不出现在工具栏，仅 HUD 图标）：
/// 承接原丛刃效果——挥刀后窗口内按火刀叠层、层数 >0 时普攻按攻击开始快照加伤、
/// 3 层拼刀/冲刺/蓄力攻击消耗并燃爆、普攻消耗 1 层不燃爆、带火刀视觉。
/// 门控 = 收割者纹章 + Ionia（与其余收割者被动一致），不注册为工具、不出现在工具栏。
/// </summary>
public sealed class FireBladeDriver : IDisposable
{
    public const string IconKey = "reaper.fireblade";
    public const string IconOwner = "reaper-fireblade";

    private const int MaxLayers = 3;

    private readonly ManualLogSource _log;
    private readonly GameEventHub _events;
    private readonly StatusIconLedger _ledger;
    private readonly PassiveGate _gate;
    private readonly ReaperFireBladeOptions _options;
    private readonly Func<double, bool> _spawnExplosion;
    private readonly Action? _applyFireVisual;
    private readonly AttackSkillWindow _window;
    private int _layers;
    private bool _started;
    private bool _active;

    public FireBladeDriver(
        ManualLogSource log,
        GameEventHub events,
        StatusIconLedger ledger,
        IClock clock,
        ReaperFireBladeOptions options,
        PassiveGate gate,
        Func<double, bool> spawnExplosion,
        Action? applyFireVisual = null)
    {
        _log = log;
        _events = events;
        _ledger = ledger;
        _gate = gate ?? throw new ArgumentNullException(nameof(gate));
        _options = options;
        _spawnExplosion = spawnExplosion;
        _applyFireVisual = applyFireVisual;
        _window = new AttackSkillWindow(clock, options.WindowEnd);
        _gate.ActiveChanged += OnGateChanged;
    }

    public int Layers => _layers;

    /// <summary>门控引用（测试与外部桥接读取）。</summary>
    public PassiveGate Gate => _gate;

    /// <summary>本次攻击的伤害快照（攻击挥出时生成，命中后才消耗层数）。</summary>
    public double CurrentAttackMultiplier { get; private set; } = 1.0;

    public void Start(string currentCrestId)
    {
        if (_started) return;
        _started = true;
        _events.AttackStarted += OnAttackStarted;
        _events.SkillUsed += OnSkillUsed;
        _events.AttackResolved += OnAttack;
        _events.Parried += OnParried;
        _events.BenchRested += OnLifecycleReset;
        _events.PlayerDied += OnLifecycleReset;
        _events.SceneChanged += OnSceneChanged;
        Reset("start");
        OnGateChanged(_gate.IsActive);
    }

    public void Tick(float deltaSeconds)
    {
        if (!_started) return;
        if (!Active())
        {
            Reset("inactive");
        }
    }

    public void Dispose()
    {
        _started = false;
        _events.AttackStarted -= OnAttackStarted;
        _events.SkillUsed -= OnSkillUsed;
        _events.AttackResolved -= OnAttack;
        _events.Parried -= OnParried;
        _events.BenchRested -= OnLifecycleReset;
        _events.PlayerDied -= OnLifecycleReset;
        _events.SceneChanged -= OnSceneChanged;
        _gate.ActiveChanged -= OnGateChanged;
        Reset("driver disposed");
    }

    private void OnAttackStarted()
    {
        if (!Active()) return;
        _window.OnAttack();
        CurrentAttackMultiplier = _layers > 0 ? 1.0 + 2.0 * _options.FireBuffBonus : 1.0;
        if (_layers > 0)
        {
            try
            {
                _applyFireVisual?.Invoke();
            }
            catch (Exception ex)
            {
                _log.LogWarning($"[FireBlade] fire visual failed: {ex.Message}");
            }
        }
    }

    private void OnSkillUsed(SkillUseEvent e)
    {
        if (!Active()) return;
        if (_window.TryConsumeIn(_options.PreciseStart, _options.PreciseEnd))
        {
            AddLayers(3);
        }
        else if (_window.TryConsumeIn(_options.WindowStart, _options.WindowEnd))
        {
            AddLayers(1);
        }
        else
        {
            _window.Clear();
        }
    }

    private void OnAttack(AttackEvent e)
    {
        if (!Active() || e.IsAdditionalDamage) return;

        if (e.Kind == AttackKind.Normal)
        {
            if (_layers <= 0) return;
            _layers--;
            SetIcon();
            _log.LogDebug($"[FireBlade] normal attack consumed 1 layer ({_layers} left), no explosion.");
            return;
        }

        if ((e.Kind == AttackKind.Dash || e.Kind == AttackKind.Charge) && _layers >= MaxLayers)
        {
            SpawnExplosionForAttack(e.BaseDamage);
        }
    }

    private void OnParried()
    {
        if (!Active()) return;
        if (_layers >= MaxLayers)
        {
            SpawnExplosion(_options.ParryExplosionDamage);
        }
    }

    private void SpawnExplosionForAttack(double baseDamage) =>
        SpawnExplosion(baseDamage * _options.ExplosionDamageMultiplier);

    private void SpawnExplosion(double damage)
    {
        var ok = false;
        try
        {
            ok = _spawnExplosion(damage);
        }
        catch (Exception ex)
        {
            _log.LogWarning($"[FireBlade] explosion spawn threw: {ex.Message}");
        }
        _log.LogDebug($"[FireBlade] explosion consumed 3 layers: damage={damage}, spawned={ok}.");
        _layers = 0;
        SetIcon();
    }

    private void AddLayers(int amount)
    {
        _layers = Math.Min(MaxLayers, _layers + amount);
        SetIcon();
        _log.LogDebug($"[FireBlade] fire-blade window hit: +{amount} layer(s) ({_layers}/{MaxLayers}).");
    }

    private void OnGateChanged(bool active)
    {
        _active = active;
        if (!active) Reset("gate closed");
    }

    private void OnSceneChanged(string scene) => OnLifecycleReset();

    private void OnLifecycleReset() => Reset("lifecycle reset");

    private void Reset(string reason)
    {
        var changed = _layers != 0 || CurrentAttackMultiplier != 1.0;
        _layers = 0;
        CurrentAttackMultiplier = 1.0;
        _window.Clear();
        SetIcon();
        if (changed)
        {
            _log.LogDebug($"[FireBlade] reset ({reason}).");
        }
    }

    private void SetIcon() => _ledger.Set(IconKey, IconOwner, _layers);

    private bool Active() => _started && _active && _options.Enabled;
}
