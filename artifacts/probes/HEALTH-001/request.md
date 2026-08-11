# HEALTH-001 生命血系统探针请求

> 日期：2026-08-10
> 状态：FSM/对象路径已静态+运行导出（E1，2026-08-11）；剩余运行期验证项见第 2 节
> 涉及 Feature ID：SYS-HEALTH-001~010、BEA-003、BEA-004、BEA-041、WIT-005、WIT-041

## 1. 需要验证的逻辑 ID 与候选 Key

| 逻辑 ID | 候选成员 | 证据等级 | 用途 |
|---|---|---|---|
| `beast.enhancement.heal-time-left` | `WarriorCrestStateInfo.RageHealTimeLeft` | U | BEA-003 强化期回血配额是否耗尽 |
| `tool.lifeblood-syringe.id` | `ToolItemManager.GetAllTools()` 中名为 `Lifeblood Syringe` 的工具 | U/E3 | 生质液瓶佩戴判定（SYS-HEALTH-009） |
| `player.heal.resolved` | `HeroController.AddHealth(int)` 调用者：缚丝吸血 / 蓄力攻击 | E0（入口）/ U（来源分类） | 女巫绿血只来自缚丝吸血；野兽蓄力回血判定 |
| 生命血 HUD 模板 | 原版生命血（蓝血）面罩格子对象路径与 FSM/动画 | E1 | 路径 `Hud Canvas/Health/Blue Health(Clone)`（运行日志）；prefab `localpoolprefabs_assets_shared.bundle → Blue Health`（FSM 导出）；动画 Blue Appear/Idle/Break/Break Fast |

## 2. 需要在游戏内执行的动作

1. ~~用 CUEP 打开 HUD，确认“蓝血/生命血面罩”路径与组件~~（已完成：路径/组件见 `查证笔记.md` 1.28；截图仍可补充）。
2. 装备 `Lifeblood Syringe`（生质液瓶），在 CUEP/日志中确认
   `ToolItemManager.GetToolByName("Lifeblood Syringe")` 返回非空，并记录其 `Type/BaseStorageAmount`。
   （佩戴判定已在运行日志确认 `equipped=True`；`GetAllTools()` 全量清单仍待导出。）
3. 野兽（Warrior）进入强化状态，把强化期回血打到上限后：
   - 用蓄力攻击命中敌人，观察是否触发 `HeroController.AddHealth(1)` 以及
     `WarriorState.RageHealTimeLeft` 的数值变化；
   - 记录本次蓄力攻击命中的敌人数量，确认“回 1 格血”是每次攻击一次还是每命中一次。
4. 女巫（Witch）装备生质液瓶，满血状态下使用缚丝吸血：
   - 记录 AddHealth 调用链（谁调用、参数、来源），确认能否用“BindCompleted 事件+时间窗”分类；
   - 满血溢出的 1~N 格是否应转为绿血（上限 9）。
5. 分别测试：坐椅子、死亡、切换纹章后红/绿血是否清除或转蓝，确认生命周期默认值。
6. 运行期补拍：蓝血生成/击碎/满 9 溢出特效（`Blue_Health_Overblue_HUD_burst` / drips）与
   `blue_health_display` 的 `Start Idle` / `Init` 变量实际值；`PersonalObjectPool` 回收是否回池。

## 3. 需要导出的资料

- `artifacts/probes/HEALTH-001/types.txt`：`WarriorCrestStateInfo`、`RadialHudIcon`、
  生命血面罩组件类型的完整反编译签名（含 `RageHealTimeLeft` 字段）。
- `artifacts/probes/HEALTH-001/call-chain.md`：`AddHealth` 的上游调用链（缚丝吸血/蓄力攻击）。
- `artifacts/probes/HEALTH-001/runtime-log.txt`：开启 `Debug.TraceEvents=true` 后的
  HealRequested/HealResolved/EnemyDamageResolved 日志片段。
- `artifacts/probes/HEALTH-001/screenshots/`：HUD 对象树、生命血贴图/动画截图（可选补充）。
- FSM 静态导出已存 `artifacts/probes/HEALTH-001/fsm-dump/output/`（102 个 FSM，含 `Blue Health Control` / `blue_health_display` / `health_display` 等全量文本）。

## 4. 拿到证据后会修改的文件

- `config/game-bindings.json`：把 `player.beast.heal-time-left` 与工具 ID 升级为 E1（或改候选名）。
- `src/CrestsEvolve/GameInterop/MarkedHealthBridge.cs`：正式启用 `RageHealTimeLeft` 配额判定。
- `src/CrestsEvolve/GameInterop/MarkedHealthVisualHost.cs`：实现生命血克隆/着色/动画。
- 按用户选择：若改为直接改 FSM 实现红/绿血，将新增 FsmUtil 运行时 FSM 旁路/克隆方案（基于 1.28 导出的 FSM 结构）。
- `docs/03_功能整合.md`：BEA-003/BEA-004/WIT-005 状态更新为“已实现（本机已验证）”。

## 5. 不依赖本证据已可完成的部分

- 纯逻辑 `MarkedHealthService` / `BeastEnhancementHealTracker` / `MarkedHealthNegotiator`；
- 溢出转红/绿（生质液瓶佩戴由配置门控，默认候选 ID）；
- 换纹章转蓝、坐椅/死亡清空的生命周期默认值；
- UI 投影中的红/绿/紫/蓝/碎面甲计数。
