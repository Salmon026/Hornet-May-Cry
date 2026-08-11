using System;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// 普攻挥出信号（NailAttackBase.OnSlashStarting Postfix）：
/// 从刃窗口的计时起点，也用于 Wanderer 距离缩放的既有补丁共存。
/// </summary>
public static class AttackStartedSignalPatch
{
    public static Action? AttackStarted;

    public static void Postfix() => AttackStarted?.Invoke();
}
