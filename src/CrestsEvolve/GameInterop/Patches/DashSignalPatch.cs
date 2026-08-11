using System;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// 冲刺信号（迅捷步伐叠层用）：HeroController.Dash() Postfix 发布事件。
/// Dash() 为 E1 反编译确认的私有可补丁方法。
/// </summary>
public static class DashSignalPatch
{
    public static Action? DashStarted { get; set; }

    public static void Postfix() => DashStarted?.Invoke();
}
