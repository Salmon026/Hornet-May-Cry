# 反编译：亡怒输入与状态 Key（MCP，2026-08-11）

## 来源

| 项 | 值 |
|---|---|
| 程序集 | `C:\Program Files (x86)\Steam\steamapps\common\Hollow Knight Silksong\Hollow Knight Silksong_Data\Managed\Assembly-CSharp.dll` |
| 程序集 SHA-256 | `70713BB2B1F1B0C4C6B7007FA6A8446CF79818CB5E308C48C094C4D1DE7114BB`（沿用 `artifacts/environment-report.md`） |
| MVID | `d16b7df8836a4f5694711c32983a4eee` |
| Steam BuildID | 22479045（`appmanifest_1030300.acf`，2026-03-25） |
| 工具 | DecompilerServer 1.3.7.0（MCP），经 `tools/decompiler_mcp_client.py` stdio 驱动 |
| 日期 | 2026-08-11 |

## 生成命令

```powershell
# 1) 构造请求文件（MCP tools/call JSON 数组）
# 2) 单次会话批量执行：
python tools/decompiler_mcp_client.py req_batchN.json out_batchN.json
# 3) 汇总/摘录（本次使用的提取脚本在会话临时目录，产物已固化到本目录）
```

原始请求/响应批次保存在会话临时目录；本目录 `mcp-evidence.json` 为去重后的关键响应汇总（含类型成员、反编译源码、resolve 结果）。

## 文件清单

| 文件 | 内容 |
|---|---|
| `HeroActions_input_actions.cs` | `HeroActions` 全部 PlayerAction 字段 + `InputHandler.ActionButtonToPlayerAction` 映射（含 Cast/QuickCast/Up/Down 等） |
| `HeroActionButton_enum.cs` | `GlobalEnums.HeroActionButton` 枚举成员 |
| `WarriorRage_state.cs` | `WarriorCrestStateInfo` 字段、`BindCompleted`、`ResetWarriorCrestState`、`ResetWarriorRageEffect`、`GetRageModeHealCap`、`NailHitEnemy`（狂暴命中回血/配额） |
| `HeroController_Update_warrior_timer.cs` | `HeroController.Update` 中 `RageEffectTimeLeft/RageHealTimeLeft` 倒计时与重置块 |
| `FracturedMask_health.cs` | `Gameplay.FracturedMaskTool`、`PlayerData.TakeHealth`、`HeroController.TakeQuickDamage/DoSpecialDamage` + `ToolItem.IsEquipped/SavedData/AmountLeft` |
| `MaxHealth_projection.cs` | `PlayerData.health/maxHealth/maxHealthBase/healthBlue/CurrentMaxHealth/AddHealth/AddToMaxHealth/MaxHealth` 与 `HeroController.MaxHealth/MaxHealthKeepBlue/AddToMaxHealth` |
| `BlueHealth_component.cs` | `BlueHealth` 组件成员 + `PlayerData.healthBlue` 使用点 |
| `Gameplay_rage_hunter_fields.cs` | `GlobalSettings.Gameplay` 狂暴/猎手连击字段属性汇总 |
| `mcp-evidence.json` | MCP 关键响应原始证据（去重） |

## 关键结论

1. 治疗/缚丝输入动作 = `HeroActions.Cast`（`HeroActionButton.CAST → inputActions.Cast`）；`QuickCast` 是独立技能动作。Rage 上+治疗组合键应绑定 `Up` + `Cast`（仍建议运行探针确认 Bind FSM 触发）。
2. 碎面甲 = `Gameplay.FracturedMaskTool`（`ToolItem`）：`IsEquipped && SavedData.AmountLeft > 0` 为“完好碎面甲”，`TakeHealth` 中 `allowFracturedMaskBreak` 会把 `AmountLeft` 置 0。
3. 狂暴状态 = `HeroController.WarriorState`（`WarriorCrestStateInfo`）：`IsInRageMode`、`RageEffectTimeLeft`（视觉剩余）、`RageHealTimeLeft`（整体窗口，到 0 重置整个狂暴）、`RageModeHealCount`、`LastHealAttack`；回血配额 = `GetRageModeHealCap()`（3 或 4，MultibindTool 时 4）。
4. 临时血量上限投影 = `PlayerData.maxHealth`（`CurrentMaxHealth` 仅叠加 BossSequence Bound 限制）；原版修改入口为 `PlayerData.AddToMaxHealth`/`MaxHealth`。
5. 蓝血 = `PlayerData.healthBlue` + `BlueHealth.ActiveCount`。
6. 狂暴伤害倍率 = `Gameplay.WarriorDamageMultiplier`；狂暴计时 = `Gameplay.WarriorRageDuration/WarriorRageGraceTime/WarriorRageHitAddTimePerHit/WarriorRageDamagedRemoveTime`。
