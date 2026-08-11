using System;
using CrestsEvolve.Core.Balance;

namespace CrestsEvolve.Core.Health;

public enum HealSourceKind { Unknown, General, Bind, ChargedAttack }

public sealed record HealContext(
    int Requested,
    int MissingWhiteHealth,
    string SourceTag,
    HealSourceKind SourceKind,
    bool BeastCrestActive,
    bool WitchCrestActive,
    bool LifebloodSyringeEquipped,
    bool BeastEnhancementActive);

public sealed record MarkedHealResult(
    int WhiteHealthApplied,
    int Overflow,
    int ConvertedUnits,
    string? ConvertedTo,
    bool BeastQuotaBypass);

public sealed record MarkedHealthSnapshot(
    int Red,
    int Green,
    int Purple,
    int Blue,
    int ShardRepairCount,
    int ShardRepairRemainder);

/// <summary>
/// 红/绿血门控与投影：PlayerData.healthBlue 是唯一蓝血值，红/绿只是当前纹章的染色。
/// 正常野兽/女巫上限 8；女巫亡怒plus（超级亡怒）上限 99；退出后钳回 8。
/// 溢出超过上限直接丢弃；自定义模式下阻断原版 9 格等离子化。
/// </summary>
public sealed class MarkedHealthService
{
    public const int BeastCap = 8;
    public const int WitchCap = 8;
    public const int WitchSuperRageCap = 99;
    public const int VanillaBlueCap = 9;

    private readonly HealthBalanceOptions _options;
    private readonly Func<int> _readBlueHealth;
    private readonly Func<int> _readQueuedBlueHealth;
    private readonly Func<string> _currentCrestId;
    private readonly Func<bool> _isWitchSuperRage;
    private readonly Action<int> _setBlueHealth;
    private bool _lastWitchSuperRage;
    private int _beastShardRepairCount;
    private int _beastShardRepairRemainder;
    private int _witchBlueRemainder;

    public MarkedHealthService(
        HealthBalanceOptions options,
        Func<int> readBlueHealth,
        Func<int> readQueuedBlueHealth,
        Func<string> currentCrestId,
        Func<bool> isWitchSuperRage,
        Action<int> setBlueHealth,
        int beastSuperRageRepairCap = 6)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _readBlueHealth = readBlueHealth ?? throw new ArgumentNullException(nameof(readBlueHealth));
        _readQueuedBlueHealth = readQueuedBlueHealth ?? throw new ArgumentNullException(nameof(readQueuedBlueHealth));
        _currentCrestId = currentCrestId ?? throw new ArgumentNullException(nameof(currentCrestId));
        _isWitchSuperRage = isWitchSuperRage ?? throw new ArgumentNullException(nameof(isWitchSuperRage));
        _setBlueHealth = setBlueHealth ?? throw new ArgumentNullException(nameof(setBlueHealth));
        if (beastSuperRageRepairCap <= 0) throw new ArgumentOutOfRangeException(nameof(beastSuperRageRepairCap));
        BeastSuperRageRepairCap = beastSuperRageRepairCap;
        BeastTracker = new BeastEnhancementHealTracker(options.BeastEnhancementHealCap);
        _lastWitchSuperRage = isWitchSuperRage();
    }

    public event Action? Changed;

    public HealthBalanceOptions Options => _options;
    public int BeastSuperRageRepairCap { get; }
    public BeastEnhancementHealTracker BeastTracker { get; }

    public bool IsCustomModeActive
    {
        get
        {
            var crest = _currentCrestId() ?? string.Empty;
            return BlueHealthTintResolver.IsBeastCrest(crest) || BlueHealthTintResolver.IsWitchCrest(crest);
        }
    }

    public int CurrentCap
    {
        get
        {
            var crest = _currentCrestId() ?? string.Empty;
            if (BlueHealthTintResolver.IsBeastCrest(crest)) return BeastCap;
            if (BlueHealthTintResolver.IsWitchCrest(crest)) return _isWitchSuperRage() ? WitchSuperRageCap : WitchCap;
            return VanillaBlueCap;
        }
    }

    public MarkedHealthSnapshot Snapshot
    {
        get
        {
            var blue = Math.Max(0, _readBlueHealth()) + Math.Max(0, _readQueuedBlueHealth());
            var crest = _currentCrestId() ?? string.Empty;
            return new MarkedHealthSnapshot(
                Red: BlueHealthTintResolver.IsBeastCrest(crest) ? blue : 0,
                Green: BlueHealthTintResolver.IsWitchCrest(crest) ? blue : 0,
                Purple: 0,
                Blue: blue,
                ShardRepairCount: _beastShardRepairCount,
                ShardRepairRemainder: _beastShardRepairRemainder);
        }
    }

    /// <summary>野兽亡怒plus：回血按累计 3 点转 1 次碎面甲修复次数（上限 BeastSuperRageRepairCap）。</summary>
    public void HandleBeastSuperRageHeal(int amount)
    {
        if (amount <= 0) return;
        var before = _beastShardRepairCount;
        _beastShardRepairRemainder += amount;
        while (_beastShardRepairRemainder >= 3 && _beastShardRepairCount < BeastSuperRageRepairCap)
        {
            _beastShardRepairRemainder -= 3;
            _beastShardRepairCount++;
        }
        if (_beastShardRepairCount != before) RaiseChanged();
    }

    /// <summary>野兽亡怒plus：缚丝完成额外 +1 修复次数（上限 BeastSuperRageRepairCap）。</summary>
    public void GrantBeastSuperRageRepair(int count = 1)
    {
        if (count <= 0) return;
        var before = _beastShardRepairCount;
        _beastShardRepairCount = Math.Min(BeastSuperRageRepairCap, _beastShardRepairCount + count);
        if (_beastShardRepairCount != before) RaiseChanged();
    }

    /// <summary>野兽亡怒plus：面甲破损自动修复时消耗 1 次修复次数。</summary>
    public bool TryConsumeBeastSuperRageRepair()
    {
        if (_beastShardRepairCount <= 0) return false;
        _beastShardRepairCount--;
        RaiseChanged();
        return true;
    }

    /// <summary>女巫亡怒plus：回血按累计 2 点转 1 格蓝血（上限由 CurrentCap=99 控制）。</summary>
    public void HandleWitchSuperRageHeal(int amount)
    {
        if (amount <= 0) return;
        _witchBlueRemainder += amount;
        var units = _witchBlueRemainder / 2;
        if (units <= 0) return;
        var added = TryAddBlueHealth(units);
        _witchBlueRemainder -= added * 2;
    }

    /// <summary>退出超级亡怒/失效时清空野兽与女巫的累计转换状态。</summary>
    public void ResetSuperRageConversion()
    {
        var changed = _beastShardRepairCount != 0
            || _beastShardRepairRemainder != 0
            || _witchBlueRemainder != 0;
        _beastShardRepairCount = 0;
        _beastShardRepairRemainder = 0;
        _witchBlueRemainder = 0;
        if (changed) RaiseChanged();
    }

    public MarkedHealResult HandleHeal(HealContext context)
    {
        var requested = Math.Max(0, context.Requested);
        if (requested <= 0) return new MarkedHealResult(0, 0, 0, null, false);

        var missing = Math.Max(0, context.MissingWhiteHealth);
        var white = Math.Min(requested, missing);
        var overflow = requested - white;

        var bypass = false;
        if (context.BeastCrestActive && context.BeastEnhancementActive && BeastTracker.QuotaTrackingEnabled)
        {
            if (context.SourceKind == HealSourceKind.ChargedAttack)
            {
                bypass = BeastTracker.IsExhausted;
            }
            else
            {
                BeastTracker.TryConsumeNormal(requested);
            }
        }

        string? convertedTo = null;
        var converted = 0;
        if (overflow > 0 && context.LifebloodSyringeEquipped)
        {
            if (context.BeastCrestActive && context.BeastEnhancementActive)
            {
                convertedTo = "red";
                converted = TryAddBlueHealth(overflow);
            }
            else if (context.WitchCrestActive && context.SourceKind == HealSourceKind.Bind)
            {
                convertedTo = "green";
                converted = TryAddBlueHealth(overflow);
            }
        }

        if (converted > 0) RaiseChanged();
        return new MarkedHealResult(white, overflow, converted, convertedTo, bypass);
    }

    /// <summary>野兽/女巫门控溢出与被动授予的统一入口；超过当前上限的部分直接丢弃。</summary>
    public int TryAddBlueHealth(int amount)
    {
        if (amount <= 0) return 0;
        var current = Math.Max(0, _readBlueHealth()) + Math.Max(0, _readQueuedBlueHealth());
        var added = Math.Min(amount, Math.Max(0, CurrentCap - current));
        if (added <= 0) return 0;
        _setBlueHealth(Math.Max(0, _readBlueHealth()) + added);
        RaiseChanged();
        return added;
    }

    public int GrantRed(int amount) => TryAddBlueHealth(amount);

    public int GrantGreen(int amount) => TryAddBlueHealth(amount);

    public bool IsBeastChargedAttackAllowedAtQuota() =>
        _options.BeastChargedAttackHealAtQuota &&
        BeastTracker.QuotaTrackingEnabled &&
        BeastTracker.IsExhausted;

    /// <summary>切回野兽/女巫时，把清蓝前数量 N 按当前上限写入 healthBlue。</summary>
    public void SetHealthBlueForEntry(int count)
    {
        var value = Math.Min(Math.Max(0, count), CurrentCap);
        _setBlueHealth(value);
        RaiseChanged();
    }

    /// <summary>由 ModBootstrap 在 RageFeature.Changed 时调用；退出女巫亡怒plus把 99 钳回 8。</summary>
    public void TickSuperRage(bool active)
    {
        if (_lastWitchSuperRage && !active && BlueHealthTintResolver.IsWitchCrest(_currentCrestId() ?? string.Empty))
        {
            var current = Math.Max(0, _readBlueHealth());
            if (current > WitchCap)
            {
                _setBlueHealth(WitchCap);
                RaiseChanged();
            }
        }
        _lastWitchSuperRage = active;
    }

    public void OnCrestSwitch()
    {
        BeastTracker.Reset();
        RaiseChanged();
    }

    public void OnBenchRested()
    {
        BeastTracker.Reset();
        if (IsCustomModeActive) SetHealthBlueForEntry(0);
        RaiseChanged();
    }

    public void OnPlayerDied()
    {
        BeastTracker.Reset();
        if (IsCustomModeActive) SetHealthBlueForEntry(0);
        RaiseChanged();
    }

    public void OnSceneChanged()
    {
        // 自定义红/绿跨场景保留，视觉由 BlueHealthTintBridge.RefreshAll 在场景切换后重染。
    }

    private void RaiseChanged() => Changed?.Invoke();
}
