using BepInEx.Logging;

namespace CrestsEvolve.UI;

/// <summary>
/// 默认 UI 投影消费端：只打日志，便于在真实 UI 完成前验证数据流。
/// </summary>
public sealed class LogUiPresenter : IUiPresenter
{
    /// <summary>是否打印投影日志；默认关闭，由 Debug.StatusIconSnapshotLogging 开启。</summary>
    public static bool Verbose { get; set; }

    private readonly ManualLogSource _log;

    public LogUiPresenter(ManualLogSource log) => _log = log;

    public void Present(UiProjection projection)
    {
        if (!Verbose) return;
        _log.LogDebug(
            $"[UiProjection] crest={projection.CrestId} rev={projection.Revision} " +
            $"stacks={projection.EnhancementStacks} remaining={projection.RemainingSeconds:F1} " +
            $"marked=({projection.RedMarkedHealth}R/{projection.GreenMarkedHealth}G/" +
            $"{projection.PurpleMarkedHealth}P/{projection.BlueMarkedHealth}B/" +
            $"overflow={projection.RedOverflow}R/{projection.GreenOverflow}G) " +
            $"rage={projection.Rage} superRage={projection.SuperRage} special={projection.SpecialMode} " +
            $"charmOffset={projection.CharmLevelOffset} shield={projection.SilkShieldRemaining} " +
            $"rageRemaining={projection.RageRemainingSeconds:F1}");
    }

    public void Hide()
    {
        if (Verbose) _log.LogDebug("[UiProjection] hidden");
    }
}
