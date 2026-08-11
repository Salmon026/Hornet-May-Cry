# 探针：女巫/建筑师/萨满普通亡怒的对象名与数值（SYS-RAGE-008）

- 日期：2026-08-11
- 逻辑 ID：WIT-020~023、ARC-020（伤害部分）、SHA-020/021
- 状态：U，等待运行证据

## 目标

把普通亡怒里“Source 对象名启发式”替换为 E1 确认的路径/字段；并校准占位数值。

## 已确认事实

- `HealthManager.Hit(HitInstance)` 为公开方法（E1 反编译）；`HitInstance.RepresentingTool` 为工具伤害识别字段（E1）。
- `HeroController.Dash()` 私有方法每帧调用（E1）；`cState.dashing` 为冲刺状态标志（E1）。
- 锯齿环工具内部 ID = `Brolly Spike`（xlsx 第 2 页 + `ToolCatalog`/蓝工具接线均使用，E3/E1 工具名）。
- 原版暴击结算：`HealthManager.Hit` 内 `CriticalHit=true` 时按 `Gameplay.WandererCritMultiplier` 乘伤并播放暴击特效（E1）。

## 需要验证的调用链

1. 女巫冲刺伤害（WIT-020）：
   - 冲刺扫掠半径 1.2 是否符合期望命中范围（UnityExplorer 查看冲刺命中框/玩家碰撞体尺寸）；
   - 每段冲刺每个敌人只命中一次的体验是否正常（当前 `HashSet<HealthManager>` 去重）。
2. 锯齿环（WIT-021）：
   - 装备 Brolly Spike 后命中敌人时，`HitInstance.RepresentingTool.name` 与 `HitInstance.Source.name` 实际值；
   - 暴击率 10% 是否为 xlsx 期望（xlsx 未给数值，当前为占位）。
3. 缚丝回血技能（WIT-022）：
   - 女巫 Bind 命中时 `HitInstance.Source.name` 实际值（当前按“含 Bind”匹配）；
   - Witch Bind 命中框子对象名（当前按 Damager/Tendril 匹配并缩放 localScale；参考 CrestOptimizer 行为，需确认是否还有其它子对象参与判定范围）。
4. 萨满剑气（SHA-020/021）：
   - 剑气/Rune Rage 波命中时 `HitInstance.Source.name` 实际值（当前按含 Wave/Rune 匹配）；
   - 蓄力斩命中时 `Source.name` 是否含 “Charge Slash”（当前按该字符串匹配）；
   - 剑气命中是否同时触发原版 `SilkGain`（决定“叠加回复”是否会重复计数）。

## 游戏内操作

- 装备亡者之怒 + 女巫/建筑师/萨满，保持一格血进入亡怒；
- 分别用冲刺、Brolly Spike、Bind、剑气/蓄力斩命中敌人，在日志/UnityExplorer 中导出每次 `HitInstance`（Source、RepresentingTool、AttackType、DamageDealt、CriticalHit）；
- 用 UnityExplorer 查看 Witch Bind 对象层级与命中框子对象名、缩放前后 localScale。

## 证据拿到后会修改

- `WitchRageDashPatch.DashSweepRadius`、`WitchRageDamagePatch` / `ShamanRageDamagePatch` 的 Source 名匹配改为 E1 对象名/字段；
- `WitchBindRangeScaler` 的 Damager/Tendril 匹配改为 E1 路径；
- 如有必要更新 `config/game-bindings.json` 与 `查证笔记.md`。

## 不依赖该证据已完成的部分

- 三个纹章的门控进入/退出（`IRageBehavior`）、数值配置与校验、伤害倍率（Bind ×1.5、下劈 ×1.5、工具 ×1.75）、暴击置位、剑气回丝、冲刺直伤均已实现并有纯逻辑测试；对象名不匹配时功能静默不生效，不会破坏原版。
