# 测试报告：Phase 3 纯逻辑核心（2026-08-08）

## 环境

- 机器：本机 Windows；.NET SDK 10.0.302。
- 测试目标：`tests/CrestsEvolve.Core.Tests`（xUnit，net10.0），引用 `src/CrestsEvolve`（netstandard2.1，含本机 `Assembly-CSharp.dll` 编译引用，测试不调用游戏运行时）。
- 游戏事实参考：Steam BuildID 22479045、Unity 6000.0.50f1、BepInEx 5.4.23.4（见 `artifacts/environment-report.md`）。

## 命令与结果

```powershell
dotnet test tests\CrestsEvolve.Core.Tests\CrestsEvolve.Core.Tests.csproj -c Debug --nologo
```

结果：**通过 62 / 失败 0 / 跳过 0**，测试持续时间 41 ms。

## 覆盖内容

| 被测类 | 覆盖点 |
|---|---|
| `TimedStackCounter` | 阈值（6/12）只触发一次、刷新倒计时、过期只触发一次、清零、负数钳制、非法构造 |
| `DamagePipeline` | 修饰器按 Order 执行且审计可重建、暴击在修饰后统一结算、追加伤害默认不重入管线、多段攻击首刀专属、最终伤害钳制、重复 ID 拒绝 |
| `SilkShieldPolicy` | 0 丝全伤、部分吸收只按整单位、足额吸收不退出强化、两格伤害、非法输入抛错 |
| `MarkedHealthPool` / `HealthConversionService` | 2/3 点余数累计不丢精度、容量上限、消耗钳制、清空、先白血后溢出转换、负数钳制 |
| `ResourceLedger` / `VirtualToolService` | 预留扣减、Commit 持久、未提交/异常/失败自动回滚、重复 Dispose 不重复退款、失败事务不可 Commit |
| `InputChordRouter` | 优先级、菜单/无控制权禁用、同帧单动作、长按优先短按、Consume 标志、状态谓词 |
| `InvulnerabilityLeaseService` | 重叠来源全部释放才恢复可受伤、超时清扫、最小时长、清空、非法来源 |
| `CrestRuntimeState` | 激活重置瞬态、类型化读写、Revision 递增 |
| `CrestSwapQueue`（新增纯逻辑） | 单请求、覆盖策略保留 Dash 标记、稳定帧门、安全门、超时取消、消费后清空 |

## 证据等级与边界

- 全部测试为 CUSTOM（仓库自有纯逻辑代码），不涉及、也不证明任何游戏内部 Key。
- `CrestSwapQueue` 按 `skills/crests-evolve/references/CREST_SWITCH_SAFETY.md` 第 3 节设计；尚未接入 `CrestQuickSwitchIntegration`，接入后需补 skill 测试矩阵 11.2 的游戏内回归。
- 契约校验（`python skills/crests-evolve/scripts/validate_contract.py .`）：PASSED，2 个既有警告不变。
