# 测试报告：横向共享系统第一批（2026-08-09）

## 内容

- 亡怒框架：`RageStateMachine` + `IRageBehavior`（通用规则 + 纹章策略钩子），纯框架不接纹章。
- 护符增强框架：`CharmEnhancementRegistry` + 特殊槽位 + 临时等级投影接口；骰子样例 HUN-030（等级 3/5/7%，强化 +1/+2%，数值来自 Balance）。
- 伤害协商：`DamageNegotiationService` 三分支（Allow/Cancel/AbsorbWithSilk），`TakeDamage` Prefix 可取消/改写；`ReflectionGameApi` 实装丝线读写。
- 攻击/暴击/Buff：`CritChanceModifier`、`PityCritCounter/Modifier`、`IRandom`/`UnityRandom`、`BuffState`。
- 生命与工具：`MarkedHealthPool.ConsumeAll`、`Magazine` 弹夹念珠守恒。
- UI/输入：`UiProjection` 新字段（护符偏移/丝线护盾/亡怒剩余）；`InputChordRouter` 组合键助手。

## 自动测试

```powershell
dotnet test tests\CrestsEvolve.Core.Tests\CrestsEvolve.Core.Tests.csproj -c Debug
```

结果：**通过 166 / 失败 0 / 跳过 0**（108 + 新增 58：亡怒 10、护符注册表 7、骰子 5、伤害协商 9、Buff 7、保底暴击 4、暴击修饰器 4、弹夹 6、生命/输入/UI 适配 6）。

```powershell
python skills\crests-evolve\scripts\validate_contract.py .
```

结果：**PASSED**（4 个既有警告不变）。

## 游戏内验证（待用户操作，我读日志）

1. 插件正常加载、12 绑定 resolved（无回归）。
2. 普通被打时日志无 “Damage cancelled” 输出（无敌/护盾未激活，行为不变）。
3. 未来接线后：无敌租约/丝线护盾激活时，日志出现 “Damage cancelled by negotiation” 且实际扣血符合裁决。
4. F1 配置菜单无新增键（本批系统为纯逻辑，未新增 Balance 键）。
