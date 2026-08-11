# 探针：亡怒plus 野兽/女巫/建筑师/萨满的运行链与数值（SYS-RAGE-010）

- 日期：2026-08-11
- 逻辑 ID：BEA-022/023/024、WIT-024/025/026、ARC-022、SHA-022
- 状态：U，等待运行证据

## 目标

确认野兽纹章 ID、碎面甲 HUD 覆盖、女巫蓝血 99、工具命中回丝与技能减耗的实际运行链，并校准占位数值。

## 已确认事实

- `PlayerData.CurrentCrestID` 为当前纹章 ID（E0/E1，默认 "Hunter"）；`Gameplay.WarriorCrest.name`/`PassiveCrestIds.Beast` 为 "Warrior"（E1），本次已把 `BeastRageBehavior.CrestId` 对齐为 `warrior`，运行值待确认。
- `GameEventHub.HealRequested` 先于 `HealInterceptor` 发布（E1，`AddHealthPrefix`）；`RageHealDecision.Consume` 让拦截器吞掉原版治疗。
- `PlayerData.SilkSkillCost` getter 已由 Flea Charm Postfix 使用（E1）；`HitInstance.RepresentingTool` 为工具伤害识别字段（E1）。
- `MarkedHealthService.WitchSuperRageCap=99` 与女巫超级亡怒判定已存在（0.35.0）；野兽/女巫红绿血上限当前 8（保持现状）。

## 需要验证的调用链

1. 野兽：
   - 装备碎面甲 + 亡者之怒 + 一格血，上+治疗是否进入超级亡怒；`CurrentCrestID` 实际值（Warrior/Beast）与 `RageSnapshot.BehaviorCrestId`；
   - 超级亡怒期间原版狂暴（`WarriorState.IsInRageMode`/攻速/伤害）是否保持激活，10 秒到期/受击退出是否同时结束狂暴；
   - 回血/Bind 是否累计修复次数、面甲破损是否自动消耗并修复、HUD `tool.Fractured_Mask` 是否显示 6/6 红色。
2. 女巫：
   - 冲刺每命中回丝数（默认 1）是否合理；Bind 命中伤害/范围是否 ×2；任何回血 2:1 转蓝血且上限 99（退出超级亡怒是否回钳到 8）。
3. 建筑师：工具命中（RepresentingTool 非空）是否每击回 1 丝，普攻/技能不加成。
4. 萨满：各技能 `SilkSkillCost` 在超级亡怒下是否 -1 且下限 0；与 Flea Charm 同时生效时是否符合预期。

## 游戏内操作

- 野兽：装备碎面甲与亡者之怒，一格血上+治疗进入超级亡怒；记录狂暴状态、回血/Bind 后的修复次数、面甲破损时的 HUD 与自动修复。
- 女巫：超级亡怒下冲刺命中敌人（记录回丝）、使用 Bind（记录伤害/范围）、多次回血（记录蓝血与 99 封顶、退出后回钳）。
- 建筑师：超级亡怒下用各工具命中敌人，确认每次 +1 丝。
- 萨满：超级亡怒下释放不同技能，确认 `SilkSkillCost` 结果与 0 下限。
- UnityExplorer 导出 `PlayerData.CurrentCrestID`、`WarriorState` 字段、`tool.Fractured_Mask` HUD 状态与 `SilkSkillCost` getter 返回值。

## 证据拿到后会修改

- `BeastRageBehavior.CrestId`/注册表（如运行值为 "Beast" 则改回或加别名）；
- `Rage.WitchDashSilkPerHit`、`WitchSuperRageBind*Multiplier`、`ArchitectToolSilkPerHit` 默认值与作用域；
- `MarkedHealthService` 转换比例/上限（如用户调整）；
- 更新 `config/balance.example.json` 与 `查证笔记.md`。

## 不依赖该证据已完成的部分

- 共享门控/拦截、野兽修复次数与女巫蓝血累计、HUD 覆盖、建筑师回丝、萨满减耗的纯逻辑与接线均已实现并有测试；数值不匹配只影响强度，不影响稳定性。
