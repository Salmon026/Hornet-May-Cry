using System;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// 自定义红/绿模式下的原版蓝血/等离子化门控：
/// - AddBlueHealthQueued 重定向到 MarkedHealthService（同一 healthBlue 值 + 上限钳制）；
/// - Queue/Enter/HitMax 阻断，防止 9 格触发原版等离子化（女巫亡怒plus 可到 99）。
/// </summary>
public static class MarkedHealthGamePatches
{
    public static Func<bool> IsCustomModeActive { get; set; } = () => false;

    public static Action<int>? RedirectAddBlueHealth { get; set; }

    /// <summary>当前自定义模式蓝血上限（野兽/女巫 8、女巫亡怒plus 99），用于覆盖原版 MAX_BLUE_HEALTH=9。</summary>
    public static Func<int>? CurrentCap { get; set; }

    public static bool AddBlueHealthQueuedPrefix()
    {
        if (!IsCustomModeActive() || RedirectAddBlueHealth == null) return true;
        RedirectAddBlueHealth(1);
        return false;
    }

    /// <summary>
    /// 自定义模式下把 Blue Health Control FSM 的 MAX_BLUE_HEALTH 读取覆盖为 CurrentCap，
    /// 使野兽/女巫 8 格封顶、女巫亡怒plus 可逐格显示到 99，且不会在 9 格触发原版等离子化判断。
    /// </summary>
    public static bool GetConstantsValuePrefix(GetConstantsValue __instance)
    {
        if (__instance.variableName == null || __instance.storeValue == null) return true;
        if (!string.Equals(__instance.variableName.Value, "MAX_BLUE_HEALTH", StringComparison.Ordinal)) return true;
        if (!IsCustomModeActive() || CurrentCap == null) return true;

        __instance.storeValue.SetValue(CurrentCap());
        __instance.Finish();
        return false;
    }

    public static bool QueueLifeBloodStateQuickPrefix() => !IsCustomModeActive();

    public static bool EnterLifebloodStateQuickPrefix() => !IsCustomModeActive();

    public static bool HitMaxBlueHealthPrefix() => !IsCustomModeActive();
}
