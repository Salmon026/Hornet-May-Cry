# 测试报告：架构重构 + Needleforge 接线（2026-08-08）

## 环境

- 游戏：Steam BuildID 22479045，Unity 6000.0.50f1，BepInEx 5.4.23.4。
- 插件：CrestsEvolve 0.1.0、Needleforge 0.9.0、Silksong.FsmUtil 0.3.17、PrepatcherPlugin 1.4.0。

## 自动测试

```powershell
dotnet test tests\CrestsEvolve.Core.Tests\CrestsEvolve.Core.Tests.csproj -c Debug
```

结果：**通过 90 / 失败 0 / 跳过 0**（原 71 + ServiceContainer 5 + DashSafetyPolicy 7 + FeatureRuntime 6 + UiProjection 1）。

```powershell
python skills\crests-evolve\scripts\validate_contract.py .
```

结果：**PASSED**（4 个警告：3 个为迁移自旧快捷切换的空 catch，1 个为绑定文件资源占位符）。

## 绑定解析（对真实游戏程序集）

12/12 resolved：

```text
player.attack.resolved / player.damage.before / player.damage.after
player.heal.request / player.heal.resolved
player.silk.get / player.silk.spend
player.crest.changed   ToolItemManager::SendEquippedChangedEvent(bool)
enemy.killed           HealthManager::SendDeathEvent()
player.bench.rested    RestBenchHelper::SetOnBench(bool)
player.died            HeroController::Die(bool, bool)
scene.changed          HeroController::SceneInit()
```

## 游戏内验证

- 四个插件全部加载：Needleforge 0.9.0（GUID io.github.needleforge）→ FsmUtil 0.3.17 → PrepatcherPlugin 1.4.0 → CrestsEvolve 0.1.0。
- `Needleforge adapter bound: version=0.9.0`。
- 12 个事件补丁安装成功；`binding-report.json` 12/12 resolved。
- 实时事件：`SceneChanged`（Belltown）、`BenchRested`、`SilkChanged`（add/take）、`UiProjection`（crest/rev 递增）。
- 日志无 TypeLoad/FileNotFound；既有良性噪音：Unity log writer、UEP 缺依赖、开场场景 Game Manager 提示。

## 待游戏内确认（用户操作）

- 攻击敌人 → `AttackResolved`；被击中 → `PlayerDamageBefore/After`；治疗 → `HealRequested/HealResolved`。
- 换纹章 → `CrestChanged`；杀敌 → `EnemyKilled`；死亡 → `PlayerDied`。
- 快捷切换站立/冲刺状态回归（日志 SwapRequest/commit）。
- `BenchRested` 单次操作只触发一次（当前启动场景观察到多次 SetOnBench(true)，需确认是否属于同一坐椅动作多次调用）。

## 许可与风险

- Needleforge 0.9.0 为 GPL-3.0，编译期直接引用可能带来 GPL 义务，发布前需开发者确认许可证策略（见 `THIRD_PARTY_NOTICES.md`）。
- FsmUtil 0.3.17 与 PrepatcherPlugin 1.4.0 为 EUPL-1.2，作为运行时依赖安装。
