# 亡怒系统测试报告（2026-08-11，0.25.2）

## 范围

共享亡怒系统（SYS-RAGE-001~007）与猎手首个消费者（HUN-020~025）：

- `Core/Rage/RageStateMachine.cs`：状态机、超级亡怒计时、攻击叠层、治疗请求、受伤响应、生命周期策略、到期抑制自动重进。
- `Core/State/DecayingStackCounter.cs`：Floor 最低层数语义。
- `Core/Events/GameEventHub.cs` + `GameInterop/GameEventPatches.cs`：治疗拦截通道。
- `Features/Rage/`：`RageFeature`、`HunterRageBehavior`、`RageBinder`。
- `Features/StatusIcons/RageStatusDriver.cs`：HUD 图标消费 `RageSnapshot`。
- `Features/Crests/HunterCrestModule.cs`：亡怒最低 6 层 + 护符 2 级投影，退出恢复。
- `GameInterop/Input/RageInputSource.cs`：原生 inputActions up+heal（U 候选，找不到自动禁用）。
- `GameInterop/Patches/HunterRageDamagePatch.cs`：超级亡怒近战固定加伤。

## 自动测试

命令：

```powershell
dotnet test tests/CrestsEvolve.Core.Tests/CrestsEvolve.Core.Tests.csproj -c Debug
```

结果：422 通过 / 0 失败。

新增/更新用例：

- `RageStateMachineTests`：一格面具自动亡怒、超级亡怒自动/手动/碎面甲与蓝血阻挡、治疗刷新、到期退出、到期不立即重进（抑制）、手动重进、攻击叠层 Bonus、受伤清零、生命周期策略。
- `RageFeatureTests`：默认行为进入超级亡怒、猎手自动超级亡怒需血量上限一格、治疗拦截刷新、命中计数、受伤清零、坐椅重置。
- `RageStatusDriverTests`：亡怒/超级亡怒图标 1/1，健康/恢复/坐椅 0/1。
- `DecayingStackCounterTests`：Floor 抬升、不低于下限递减、消耗停在 Floor、Clear 随 Floor 归零。
- `BalanceOptionsTests`：`Rage` 配置校验。

## 契约校验

```powershell
python skills/crests-evolve/scripts/validate_contract.py .
```

结果：PASSED（4 个既有警告：HeroReflectionCache/NativeInputAdapter/ReflectionLookup 空 catch、game-bindings 占位符）。

## 构建与部署

```powershell
powershell -ExecutionPolicy Bypass -File tools/build.ps1
```

结果：0 错误 0 警告，已部署到 `BepInEx\plugins\CrestsEvolve`。

## 手工验证步骤（游戏内，未执行）

1. 佩戴猎手纹章，把血量打到 1 格：
   - 预期：进入亡怒（HUD `rage.fury` 显示 1/1），连击层数立即抬到 6，护符投影 2 级。
2. 血量上限为 1 且无蓝血/无碎面甲时：
   - 预期：自动进入超级亡怒，HUD 1/1，日志 `[Rage] mode changed: SuperRage`。
3. 超级亡怒期间治疗：
   - 预期：不加血，日志 `[Heal] consumed by interceptor`，剩余时间恢复 10 秒。
4. 超级亡怒期间每 6 次近战命中：
   - 预期：日志 BonusReached，伤害每次命中 +5（第 6 次后），可无限叠加。
5. 超级亡怒 10 秒到期：
   - 预期：退回普通亡怒，不会立即自动重进。
6. 上 + 治疗（原生 inputActions，动作名待探针）：
   - 预期：日志 `[RageInput][probe] bound up=... heal=...`；普通亡怒下手动进入超级亡怒。
7. 坐椅子 / 死亡：
   - 预期：亡怒与超级亡怒清空。

## 已知未验证 / 待确认

- `HasFracturedMask` 用 `MarkedHealth.ShardRepairCount > 0` 近似（U）。
- 手动进入超级亡怒未实现“血量上限变 1”（U，缺临时上限投影绑定）。
- HUN-024“中断清零”当前实现为受击清空叠加、不退出超级亡怒（待用户确认）。
- `Rage.Input.HealActionCandidates` 默认 bind/heal/focus（U），需运行探针确认真实动作名。
