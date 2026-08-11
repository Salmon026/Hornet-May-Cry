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
    int RedOverflow,
    int GreenOverflow);

/// <summary>
/// 红/绿血门控与投影：PlayerData.healthBlue 是唯一蓝血值，红/绿只是当前纹章的染色。
/// 野兽/女巫上限 8（2026-08-12 用户确认移除超级亡怒 99 与 3:1/2:1 转换）。
/// 满 8 后多余的红/绿按颜色分开累计（RedOverflow/GreenOverflow），
/// 坐椅/死亡/换纹章清空，供后续新功能转换为其他数值；自定义模式下阻断原版 9 格等离子化。
/// </summary>
public sealed class MarkedHealthService
{
    public const int BeastCap = 8;
    public const int WitchCap = 8;
    public const int VanillaBlueCap = 9;

    private readonly HealthBalanceOptions _options;
    private readonly Func<int> _readBlueHealth;
    private readonly Func<int> _readQueuedBlueHealth;
    private readonly Func<string> _currentCrestId;
    private readonly Action<int> _setBlueHealth;

    public MarkedHealthService(
        HealthBalanceOptions options,
        Func<int> readBlueHealth,
        Func<int> readQueuedBlueHealth,
        Func<string> currentCrestId,
        Action<int> setBlueHealth)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _readBlueHealth = readBlueHealth ?? throw new ArgumentNullException(nameof(readBlueHealth));
        _readQueuedBlueHealth = readQueuedBlueHealth ?? throw new ArgumentNullException(nameof(readQueuedBlueHealth));
        _currentCrestId = currentCrestId ?? throw new ArgumentNullException(nameof(currentCrestId));
        _setBlueHealth = setBlueHealth ?? throw new ArgumentNullException(nameof(setBlueHealth));
        BeastTracker = new BeastEnhancementHealTracker(options.BeastEnhancementHealCap);
    }

    public event Action? Changed;

    public HealthBalanceOptions Options => _options;
    public BeastEnhancementHealTracker BeastTracker { get; }
    public Action<string>? Diagnostic { get; set; }
    public int RedOverflow { get; private set; }
    public int GreenOverflow { get; private set; }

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
            if (BlueHealthTintResolver.IsWitchCrest(crest)) return WitchCap;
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
                RedOverflow: RedOverflow,
                GreenOverflow: GreenOverflow);
        }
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
        Trace(
            $"heal resolved: requested={requested} missingWhite={missing} white={white} " +
            $"overflow={overflow} converted={converted} kind={convertedTo ?? "none"} " +
            $"crest={_currentCrestId()} beastEnhancement={context.BeastEnhancementActive} " +
            $"syringe={context.LifebloodSyringeEquipped} source={context.SourceKind}");
        return new MarkedHealResult(white, overflow, converted, convertedTo, bypass);
    }

    /// <summary>野兽/女巫门控溢出与被动授予的统一入口；超过当前上限的部分按当前纹章颜色累计。</summary>
    public int TryAddBlueHealth(int amount)
    {
        if (amount <= 0) return 0;
        var current = Math.Max(0, _readBlueHealth()) + Math.Max(0, _readQueuedBlueHealth());
        var added = Math.Min(amount, Math.Max(0, CurrentCap - current));
        var discarded = amount - added;
        if (discarded > 0) AccumulateOverflowForCurrentCrest(discarded);
        if (added <= 0) return 0;
        _setBlueHealth(Math.Max(0, _readBlueHealth()) + added);
        RaiseChanged();
        Trace($"add blue: amount={amount} current={current} cap={CurrentCap} added={added} discarded={discarded}");
        return added;
    }

    /// <summary>满上限后多余的红/绿按当前纹章颜色累计；非野兽/女巫不累计。</summary>
    public void AccumulateOverflowForCurrentCrest(int amount)
    {
        if (amount <= 0) return;
        var crest = _currentCrestId() ?? string.Empty;
        if (BlueHealthTintResolver.IsBeastCrest(crest))
        {
            RedOverflow += amount;
        }
        else if (BlueHealthTintResolver.IsWitchCrest(crest))
        {
            GreenOverflow += amount;
        }
        else
        {
            return;
        }

        Trace(
            $"overflow accumulated: color={(BlueHealthTintResolver.IsBeastCrest(crest) ? "red" : "green")} " +
            $"amount={amount} red={RedOverflow} green={GreenOverflow}");
        RaiseChanged();
    }

    /// <summary>坐椅/死亡/换纹章时清空溢出累计；切场景保留。</summary>
    public void ResetOverflow()
    {
        if (RedOverflow == 0 && GreenOverflow == 0) return;
        RedOverflow = 0;
        GreenOverflow = 0;
        Trace("overflow reset (crest switch / bench / death)");
        RaiseChanged();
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
        Trace($"set blue for entry: count={count} clamped={value} cap={CurrentCap}");
    }

    public void OnCrestSwitch()
    {
        BeastTracker.Reset();
        ResetOverflow();
        RaiseChanged();
    }

    public void OnBenchRested()
    {
        BeastTracker.Reset();
        ResetOverflow();
        RaiseChanged();
        Trace("bench rested: beast quota reset (blue health lifecycle left to the game)");
    }

    public void OnPlayerDied()
    {
        BeastTracker.Reset();
        ResetOverflow();
        RaiseChanged();
        Trace("player died: beast quota reset (blue health lifecycle left to the game)");
    }

    public void OnSceneChanged()
    {
        // 自定义红/绿跨场景保留，视觉由 BlueHealthTintBridge.RefreshAll 在场景切换后重染。
    }

    private void RaiseChanged() => Changed?.Invoke();

    private void Trace(string message) => Diagnostic?.Invoke(message);
}
