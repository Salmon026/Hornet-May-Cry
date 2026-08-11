using System;
using CrestsEvolve.Core.Rage;
using CrestsEvolve.Core.State;
using CrestsEvolve.Core.UI;
using CrestsEvolve.Features.Rage;

namespace CrestsEvolve.Features.StatusIcons;

/// <summary>
/// 亡怒plus 白色圆环 HUD（猎手 HUN-026 / 漫步者 WAN-021 显示部分）：
/// 超级亡怒且纹章匹配时显示对应图标（max 10，白色），圆环刻度 = 剩余秒（向上取整），
/// 中心文本：猎手 = 当前平A伤害（含每 6 命中 +5），漫步者 = 当前暴击率百分比（原版 + 叠层）。
/// 数据来源只经注入 Func，不直接访问游戏类型。
/// </summary>
public sealed class RagePlusHudDriver : IDisposable
{
    public const string HunterIconKey = "hunter.super-rage";
    public const string WandererIconKey = "wanderer.super-rage";
    public const string IconOwner = "rage-plus";

    private readonly RageFeature _rage;
    private readonly StatusIconLedger _ledger;
    private readonly Func<int> _nailDamage;
    private readonly Func<double> _wandererBaseCritChance;
    private readonly double _hunterFlatPerBonus;
    private readonly double _wandererCritPerBonus;
    private bool _started;

    public RagePlusHudDriver(
        RageFeature rage,
        StatusIconLedger ledger,
        Func<int> nailDamage,
        Func<double> wandererBaseCritChance,
        double hunterFlatPerBonus,
        double wandererCritPerBonus)
    {
        _rage = rage ?? throw new ArgumentNullException(nameof(rage));
        _ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
        _nailDamage = nailDamage ?? throw new ArgumentNullException(nameof(nailDamage));
        _wandererBaseCritChance = wandererBaseCritChance ?? throw new ArgumentNullException(nameof(wandererBaseCritChance));
        _hunterFlatPerBonus = hunterFlatPerBonus;
        _wandererCritPerBonus = wandererCritPerBonus;
    }

    public void Start()
    {
        if (_started) return;
        _started = true;
        _rage.Changed += OnChanged;
        Update(_rage.Snapshot);
    }

    public void Dispose()
    {
        if (!_started) return;
        _started = false;
        _rage.Changed -= OnChanged;
        Hide(HunterIconKey);
        Hide(WandererIconKey);
    }

    /// <summary>供测试与快照变更复用：按当前超级亡怒状态刷新两个图标。</summary>
    public void Update(RageSnapshot snapshot)
    {
        var hunterActive = snapshot.Mode == RageMode.SuperRage
            && string.Equals(snapshot.BehaviorCrestId, "hunter", StringComparison.OrdinalIgnoreCase);
        if (hunterActive)
        {
            var ticks = Ticks(snapshot.RemainingSeconds);
            var damage = Math.Max(0, _nailDamage() + (int)Math.Round(snapshot.BonusCount * _hunterFlatPerBonus));
            Show(HunterIconKey, ticks, damage.ToString());
        }
        else
        {
            Hide(HunterIconKey);
        }

        var wandererActive = snapshot.Mode == RageMode.SuperRage
            && string.Equals(snapshot.BehaviorCrestId, "wanderer", StringComparison.OrdinalIgnoreCase);
        if (wandererActive)
        {
            var ticks = Ticks(snapshot.RemainingSeconds);
            var chance = Math.Min(1.0, Math.Max(0.0, _wandererBaseCritChance() + snapshot.BonusCount * _wandererCritPerBonus));
            Show(WandererIconKey, ticks, FormatPercent(chance));
        }
        else
        {
            Hide(WandererIconKey);
        }
    }

    public static int Ticks(double remainingSeconds) =>
        (int)Math.Ceiling(Math.Max(0.0, remainingSeconds));

    public static string FormatPercent(double chance) =>
        (Math.Clamp(chance, 0.0, 1.0) * 100.0).ToString("0.#") + "%";

    private void OnChanged(RageSnapshot snapshot) => Update(snapshot);

    private void Show(string key, int ticks, string text)
    {
        _ledger.SetVisible(key, IconOwner, true);
        _ledger.Set(key, IconOwner, ticks);
        _ledger.SetText(key, IconOwner, text);
    }

    private void Hide(string key)
    {
        _ledger.SetVisible(key, IconOwner, false);
        _ledger.Set(key, IconOwner, 0);
        _ledger.SetText(key, IconOwner, null);
    }
}
