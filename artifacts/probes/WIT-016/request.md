# 探针：迅捷步伐满 10 层触发原版“跳蚤蜜酿（Flea Brew）”3 秒 Buff

- 日期：2026-08-11
- 逻辑 ID：WIT-016（迅捷步伐满层奖励）
- 状态：U，等待运行证据

## 目标

在玩家获得迅捷步伐满层奖励时，直接给玩家挂上原版“Flea Brew（跳蚤蜜酿）”Buff，持续 3 秒（或按原版机制设置 3 秒），而不是只做模组内计时。

## 已确认事实

- `Flea Brew` 是红工具（`ToolItem.name = "Flea Brew"`，`ToolItemManager.GetToolByName(string)` 为 static，E1 反编译）。
- 原版相关 FSM 状态候选：`Flea Brew Kickup` / `Flea Brew Burst`（来自 AltCrests 相关 mod 反编译备注，E3/U）。
- `HeroController.Dash()` 私有可补丁（E1）；`cState.isSprinting/dashing` 与 `inputActions.Dash.IsPressed`（E1）。

## 需要验证的调用链

1. 饮用 Flea Brew 时，工具对象/英雄对象上哪个 `PlayMakerFSM`（对象路径 + FSM 名）承载 `Flea Brew Kickup` / `Flea Brew Burst`？
2. 触发该 FSM 的最小调用：`SetState` 到哪个状态？还是要发某个 Event？还是调用某个 `ToolItem`/`ToolItemManager` 方法？
3. 原版 Flea Brew Buff 的持续时长由谁维护（字段/FSM 变量/协程）？能否直接写入 3 秒？
4. 该 Buff 的 HUD/视觉/攻速效果具体由哪些成员驱动（便于确认我们“直接接原版”不会只显示图标而无效果）。

## 游戏内操作

- 装备并饮用一次 Flea Brew，在日志/UnityExplorer 中导出：饮用前后英雄 GameObject 与工具 GameObject 的 FSM 列表、状态变化、FSM 变量变化。
- 若已有其他 Mod（如 FleaBrewCooldownFix、FlintSlatePlus）源码/反编译，请一并提供其 Patch 目标与调用链。

## 证据拿到后会修改

- `GameInterop/FleaBrewApplicator.cs`：把 `TryApplyVanilla()` 从“仅记录并回退”升级为确认后的原版调用。
- 若需要，更新 `config/game-bindings.json` 与 `查证笔记.md` 记录签名/路径。

## 不依赖该证据已完成的降级

- 满 10 层触发 +1 绿血、清层、模组内 3 秒 `BuffState(Meade)` 计时与日志回退均已实现，不影响本次验收其它部分。
