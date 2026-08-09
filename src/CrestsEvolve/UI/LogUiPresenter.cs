using BepInEx.Logging;

namespace CrestsEvolve.UI;

/// <summary>
/// 默认 UI 投影消费端：只打日志，便于在真实 UI 完成前验证数据流。
/// </summary>
public sealed class LogUiPresenter : IUiPresenter
{
    private readonly ManualLogSource _log;

    public LogUiPresenter(ManualLogSource log) => _log = log;

    public void Present(UiProjection projection) =>
        _log.LogDebug(
            $"[UiProjection] crest={projection.CrestId} rev={projection.Revision} " +
            $"stacks={projection.EnhancementStacks} remaining={projection.RemainingSeconds:F1} " +
            $"rage={projection.Rage} superRage={projection.SuperRage} special={projection.SpecialMode} " +
            $"charmOffset={projection.CharmLevelOffset} shield={projection.SilkShieldRemaining} " +
            $"rageRemaining={projection.RageRemainingSeconds:F1}");

    public void Hide() => _log.LogDebug("[UiProjection] hidden");
}
