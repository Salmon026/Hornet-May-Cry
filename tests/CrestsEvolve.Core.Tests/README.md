# CrestsEvolve.Core.Tests

xUnit 自动测试项目（`net10.0`），覆盖 `Core` 纯逻辑，不依赖游戏运行时。

## 运行

```powershell
dotnet test tests\CrestsEvolve.Core.Tests\CrestsEvolve.Core.Tests.csproj -c Debug
```

当前结果（2026-08-08）：62 通过 / 0 失败。

## 覆盖矩阵

| 测试文件 | 覆盖点 |
|---|---|
| `TimedStackCounterTests` | 阈值、刷新、过期只触发一次、清零、负数钳制 |
| `DamagePipelineTests` | 修饰器顺序、暴击在修饰后结算、追加伤害不递归、多段攻击首刀、最终钳制 |
| `SilkShieldPolicyTests` | 0 丝、部分吸收、足额吸收、两格伤害、非法输入 |
| `MarkedHealthPoolTests` / `HealthConversionServiceTests` | 2/3 点余数累计、容量上限、消耗钳制、负数钳制 |
| `ResourceLedgerTests` | 成功提交、失败、异常/失败回滚、重复 Dispose |
| `InputChordRouterTests` | 优先级、菜单/无控制禁用、同帧排他、长短按、状态谓词 |
| `InvulnerabilityLeaseServiceTests` | 重叠来源、超时、最小时长、清空、非法来源 |
| `CrestRuntimeStateTests` | 激活重置、类型化读写、Revision |
| `CrestSwapQueueTests` | 覆盖策略保留 Dash 标记、稳定帧、安全门、超时、取消、消费 |

## 约定

- 测试只引用主项目的 `Core` 逻辑；所有时间通过 `FakeClock` 注入。
- `CrestSwapQueue` 目前是纯逻辑版本，尚未接入 `CrestQuickSwitchIntegration`；接入后需补充 skill 测试矩阵 11.2 的游戏内回归。
- 测试通过不代表游戏内功能完成；游戏绑定仍以 `binding-report.json` 和 E1 证据为准。
