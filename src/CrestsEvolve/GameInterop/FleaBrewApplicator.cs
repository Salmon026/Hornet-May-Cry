using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Buffs;
using CrestsEvolve.Core.Time;

namespace CrestsEvolve.GameInterop;

/// <summary>
/// 被动满层奖励的“跳蚤蜜酿”：
/// 优先尝试定位原版 Flea Brew 工具与 FSM（U，候选状态名来自相关 mod 反编译备注），
/// 未确认调用链前不发送 FSM 事件，回退模组内 BuffState(Meade, 3s) 计时并写日志。
/// </summary>
public sealed class FleaBrewApplicator
{
    public const string FleaBrewToolId = "Flea Brew";

    private readonly ManualLogSource _log;
    private readonly BuffState _buff;
    private bool _warned;

    public FleaBrewApplicator(ManualLogSource log, IClock clock, double durationSeconds = 3.0)
    {
        _log = log ?? throw new ArgumentNullException(nameof(log));
        if (durationSeconds <= 0) throw new ArgumentOutOfRangeException(nameof(durationSeconds));
        _buff = new BuffState(BuffKind.Meade, 1, durationSeconds, clock ?? throw new ArgumentNullException(nameof(clock)));
    }

    public bool IsBrewActive => _buff.IsActive;

    public double BrewRemainingSeconds => _buff.RemainingSeconds;

    public void Apply()
    {
        if (TryApplyVanilla()) return;
        _buff.Add(1, refreshDuration: true);
        WarnOnce("vanilla Flea Brew application path is unconfirmed; fell back to internal buff timer (U).");
    }

    private bool TryApplyVanilla()
    {
        try
        {
            var tool = ToolItemManager.GetToolByName(FleaBrewToolId);
            if (tool == null) return false;
            _log.LogInfo(
                $"[FleaBrew][probe] tool='{tool.name}' type='{tool.GetType().FullName}' " +
                "(U; FSM/object path pending probe, no event sent until confirmed).");
            return false;
        }
        catch (Exception ex)
        {
            WarnOnce(ex.Message);
            return false;
        }
    }

    private void WarnOnce(string message)
    {
        if (_warned) return;
        _warned = true;
        _log.LogWarning($"[FleaBrew] {message}");
    }
}
