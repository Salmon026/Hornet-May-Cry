namespace CrestsEvolve.Core.State;

/// <summary>
/// 生命周期重置原因（docs/01 Phase 9 生命周期表）。
/// 模块按原因决定清理、暂停、持久保留或转换哪些状态。
/// </summary>
public enum ResetReason
{
    CrestSwitch,
    BenchRested,
    Damaged,
    Died,
    Respawned,
    SceneChanged,
    SaveLoaded,
    Disabled,
    ToolGate,
}
