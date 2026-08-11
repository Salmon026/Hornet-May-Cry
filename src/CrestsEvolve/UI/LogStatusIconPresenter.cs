using System.Linq;
using BepInEx.Logging;

namespace CrestsEvolve.UI;

/// <summary>
/// 状态图标投影的日志消费者，用于真实 HUD 完成前验证数据流。
/// </summary>
public sealed class LogStatusIconPresenter : IStatusIconPresenter
{
    /// <summary>是否打印完整快照；默认关闭，避免计时器每秒刷屏。由 Debug.TraceEvents 开启。</summary>
    public static bool Verbose { get; set; }

    private readonly ManualLogSource _log;

    public LogStatusIconPresenter(ManualLogSource log) => _log = log;

    public void Present(StatusIconProjection projection)
    {
        if (!Verbose) return;
        _log.LogDebug(
            $"[StatusIcons] rev={projection.Revision} " +
            string.Join("; ", projection.Icons.Select(i => $"{i.Key}={i.Current}/{i.Max}")));
    }

    public void Hide() => _log.LogDebug("[StatusIcons] hidden");
}
