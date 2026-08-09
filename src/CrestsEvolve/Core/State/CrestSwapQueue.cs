using System;

namespace CrestsEvolve.Core.State;

/// <summary>
/// 换纹章请求来源（CREST_SWITCH_SAFETY.md 第 3 节）。
/// </summary>
public enum SwapOrigin
{
    Standing,
    Moving,
    Airborne,
    Attack,
    Charge,
    Dash,
    BackDash,
    DashAttack,
    Dive,
    Cutscene,
    Unknown,
}

/// <summary>
/// 一次换纹章请求（CREST_SWITCH_SAFETY.md 第 3 节要求字段）。
/// 稳定帧与超时均以帧号/无缩放时间表达，由调用方注入，Core 不依赖 Unity。
/// </summary>
public sealed record SwapRequest(
    long RequestId,
    string FromCrest,
    string ToCrest,
    SwapOrigin Origin,
    int RequestedFrame,
    double RequestedUnscaledTime,
    int EarliestFrame,
    double TimeoutSeconds,
    bool PreserveSilk,
    bool PreserveMarkedHealth,
    string Reason);

/// <summary>
/// 纯逻辑换纹章队列：同一时间只允许一个请求；新请求默认覆盖旧目标，
/// 但 Dash 系来源标记不得因覆盖而丢失（CREST_SWITCH_SAFETY.md 第 3 节）。
/// 实际安全条件（攻击/蓄力/冲刺/控制权等）由调用方以 safetyGate 提供。
/// 超时（建议 1–2 秒）后自动取消，不在过场结束后突然切换。
/// </summary>
public sealed class CrestSwapQueue
{
    private SwapRequest? _current;
    private bool _dashOriginSeen;

    public SwapRequest? Current => _current;
    public bool HasRequest => _current is not null;
    public bool IsDashOrigin => _dashOriginSeen;

    public void Enqueue(SwapRequest request)
    {
        if (request is null) throw new ArgumentNullException(nameof(request));
        if (string.IsNullOrWhiteSpace(request.ToCrest))
            throw new ArgumentException("Target crest is required.", nameof(request));
        if (request.TimeoutSeconds <= 0) throw new ArgumentOutOfRangeException(nameof(request));
        if (request.RequestedFrame < 0) throw new ArgumentOutOfRangeException(nameof(request));

        _dashOriginSeen = IsDashOriginRequest(request) || (_current is not null && _dashOriginSeen);
        _current = request;
    }

    public SwapRequest? TryDequeue(int frame, double unscaledTime, Func<SwapRequest, bool>? safetyGate = null)
    {
        var current = _current;
        if (current is null) return null;
        if (frame < current.EarliestFrame) return null;
        if (unscaledTime - current.RequestedUnscaledTime > current.TimeoutSeconds)
        {
            Cancel();
            return null;
        }
        if (safetyGate is not null && !safetyGate(current)) return null;

        _current = null;
        _dashOriginSeen = false;
        return current;
    }

    public void Cancel()
    {
        _current = null;
        _dashOriginSeen = false;
    }

    private static bool IsDashOriginRequest(SwapRequest request) =>
        request.Origin is SwapOrigin.Dash or SwapOrigin.BackDash or SwapOrigin.DashAttack;
}
