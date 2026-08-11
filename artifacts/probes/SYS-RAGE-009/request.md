# 探针：亡怒plus 猎手/漫步者/收割者的数值与运行链（SYS-RAGE-009）

- 日期：2026-08-11
- 逻辑 ID：HUN-026、WAN-021/022、REA-022/024/025
- 状态：U，等待运行证据

## 目标

校准亡怒plus 的占位数值，并确认暴击/燃爆/HUD 的实际运行链。

## 已确认事实

- `RageStateMachine` 超级亡怒计时与 `BonusCount`（每 6 次命中 +1）已 E0/E1；`RageSnapshot` 含 `RemainingSeconds`/`BonusCount`。
- `DamageEnemies.DoDamage` 消费 `HeroController.WandererState.QueuedNextHitCritical` 并清除（E1，`WandererParryCritPatch` 已在用）。
- `HealthManager.Hit(HitInstance)` 公开（E1）；`CriticalHit=true` 时原版按 `Gameplay.WandererCritMultiplier` 结算并播放暴击特效。
- `Gameplay.WandererCritChance × HeroController.GetLuckModifier()` 为原版有效暴击率（E1，已有运行日志探针）。
- 燃爆默认值对齐建筑师电刑半径：伤害 = 暴击最终伤害 ×1.0、半径 3.0m（占位）。

## 需要验证的调用链

1. 漫步者（WAN-021）：
   - 额外暴击判定作用域是否应覆盖工具/技能（当前仅 Nail/Generic/Heavy/SharpShadow，U）；
   - “中断恢复”的实际期望：当前实现=受击不清空、时间归 0/退出恢复；是否需要受击清零。
2. 收割者（REA-024）：
   - 燃爆伤害/半径是否合理（当前 = 暴击最终伤害 ×1.0、半径 3.0m）；
   - 暴击命中多个敌人时是否每个敌人都触发一段燃爆（当前是；确认是否符合期望）；
   - 首刀必暴的“每个怪物”是否按 HealthManager 实例即可（多段/分身是否需要按 AttackId 去重）。
3. 收割者缚丝充能（REA-025）：
   - `HeroController.BindCompleted` 触发时机是否覆盖女巫/多段 Bind；
   - `QueuedNextHitCritical` 对蓄力斩/冲刺斩是否同样消费（当前依赖原版，工具/技能命中不消费则充能保留）。
4. HUD（HUN-026 / WAN-021 显示）：
   - 白色圆环图标与 `Tool Icons` 行布局是否正常（`hunter.super-rage` / `wanderer.super-rage`，max 10）；
   - 中心文本在 10 秒倒计时内是否逐秒刷新（当前由 `RageFeature.Changed` 驱动，倒计时本身每帧由 Tick 更新）。

## 游戏内操作

- 装备亡者之怒 + 漫步者，一格血、上限一格进入超级亡怒：连续命中 6/12 次，观察日志/UnityExplorer 中 `HitInstance.CriticalHit` 与 HUD 中心暴击率；按治疗确认剩余时间刷新；受击确认叠层不清空。
- 装备亡者之怒 + 收割者进入超级亡怒：记录每个敌人第一刀的 `CriticalHit`；暴击时查看燃爆伤害/半径；缚丝后下一击的 `QueuedNextHitCritical` 是否被消费。
- UnityExplorer 导出 `Tool Icons` 行内两个新圆环的对象名、颜色与中心文本。

## 证据拿到后会修改

- `WandererSuperRageCritPatch` 的作用域与 `WandererSuperRageBridge` 数值；
- `ReaperSuperRagePatch` 的燃爆倍率/半径与触发频率；
- `RagePlusHudDriver` 的文本格式/刷新频率；
- 更新 `config/balance.example.json` 与 `查证笔记.md`。

## 不依赖该证据已完成的部分

- 三个纹章的超级亡怒门控、治疗/受击策略、暴击叠层计数与 HUD 数据投影、燃爆生成管线（`SpawnPlayerExplosionAt`）均已完成并有纯逻辑测试；数值不匹配时只影响强度，不影响稳定性。
