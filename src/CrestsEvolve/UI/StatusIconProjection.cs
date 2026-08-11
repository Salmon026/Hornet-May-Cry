using System;
using System.Collections.Generic;
using CrestsEvolve.Core.UI;

namespace CrestsEvolve.UI;

public sealed record StatusIconState(
    string Key,
    int Current,
    int Max,
    bool Visible = true,
    string? ColorOverride = null,
    string? CenterText = null);

public sealed record StatusIconProjection(long Revision, IReadOnlyList<StatusIconState> Icons);

public interface IStatusIconPresenter
{
    void Present(StatusIconProjection projection);
    void Hide();
}

/// <summary>
/// 订阅 StatusIconLedger，仅当 Revision 变化时把快照转成投影并推送给 Presenter。
/// </summary>
public sealed class StatusIconProjector : IDisposable
{
    /// <summary>
    /// 层数/当前值为 0 时仍允许显示的“计时器类”被动图标
    /// （正计时/充能倒计时在 0 时也代表计时进行中）。
    /// 亡怒图标单独例外：普通亡怒生效时为 0/1，由 RageStatusDriver 控制显隐。
    /// </summary>
    private static readonly HashSet<string> ZeroVisibleTimerKeys = new(StringComparer.Ordinal)
    {
        "architect.cycle",
        "shaman.cycle",
        "beast.predator",
        "beast.enhancement",
        "reaper.strong",
        "reaper.subblade",
        "architect.charge",
    };

    public static StatusIconProjector? Current { get; private set; }

    private readonly StatusIconLedger _ledger;
    private readonly IStatusIconPresenter _presenter;
    private long _lastRevision = -1;

    public StatusIconProjector(StatusIconLedger ledger, IStatusIconPresenter presenter)
    {
        _ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
        _presenter = presenter ?? throw new ArgumentNullException(nameof(presenter));
        if (Current != null) throw new InvalidOperationException("A StatusIconProjector is already active.");
        Current = this;
        _ledger.Changed += OnChanged;
        OnChanged(_ledger.Snapshot());
    }

    /// <summary>
    /// 强制推送当前快照（供晚创建的 Presenter 使用），不按 Revision 去重。
    /// </summary>
    public void Refresh()
    {
        var snapshot = _ledger.Snapshot();
        _lastRevision = snapshot.Revision;
        Present(snapshot);
    }

    private void OnChanged(StatusIconSnapshot snapshot)
    {
        if (snapshot.Revision == _lastRevision) return;
        _lastRevision = snapshot.Revision;
        Present(snapshot);
    }

    private void Present(StatusIconSnapshot snapshot)
    {
        var icons = new List<StatusIconState>(snapshot.Icons.Count);
        foreach (var icon in snapshot.Icons)
        {
            var visible = icon.Visible;
            if (visible
                && icon.Current <= 0
                && !ZeroVisibleTimerKeys.Contains(icon.Key)
                && icon.Key != "rage.fury")
            {
                visible = false;
            }
            icons.Add(new StatusIconState(
                icon.Key, icon.Current, icon.Max, visible, icon.ColorOverride, icon.Text));
        }

        _presenter.Present(new StatusIconProjection(snapshot.Revision, icons));
    }

    public void Dispose()
    {
        if (Current == this) Current = null;
        _ledger.Changed -= OnChanged;
        _presenter.Hide();
    }
}

/// <summary>
/// 同时把投影推给常驻日志 Presenter 和动态 HUD 宿主（宿主可能尚未创建）。
/// </summary>
public sealed class CompositeStatusIconPresenter : IStatusIconPresenter
{
    private readonly IStatusIconPresenter _always;
    private readonly Func<IStatusIconPresenter?> _dynamic;

    public CompositeStatusIconPresenter(IStatusIconPresenter always, Func<IStatusIconPresenter?> dynamic)
    {
        _always = always ?? throw new ArgumentNullException(nameof(always));
        _dynamic = dynamic ?? throw new ArgumentNullException(nameof(dynamic));
    }

    public void Present(StatusIconProjection projection)
    {
        _always.Present(projection);
        _dynamic()?.Present(projection);
    }

    public void Hide()
    {
        _always.Hide();
        _dynamic()?.Hide();
    }
}
