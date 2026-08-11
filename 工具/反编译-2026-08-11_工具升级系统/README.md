# 反编译-2026-08-11 工具升级系统（SYS-TOOL）

## 来源程序集

- 文件：`Hollow Knight Silksong_Data\Managed\Assembly-CSharp.dll`
- SHA-256：`70713BB2B1F1B0C4C6B7007FA6A8446CF79818CB5E308C48C094C4D1DE7114BB`
- 游戏构建：Steam BuildID 22479045 / Unity 6000.0.50f1 / Mono

## 生成命令

```powershell
$out = "工具\反编译-2026-08-11_工具升级系统"
$asm = "C:\Program Files (x86)\Steam\steamapps\common\Hollow Knight Silksong\Hollow Knight Silksong_Data\Managed\Assembly-CSharp.dll"
ilspycmd -t HitInstance            -o $out $asm
ilspycmd -t DamageEnemies          -o $out $asm
ilspycmd -t HealthManager          -o $out $asm
ilspycmd -t ToolItemStatesLiquid   -o $out $asm
ilspycmd -t ToolItemBasic          -o $out $asm
ilspycmd -t ToolItemLerpStates     -o $out $asm
ilspycmd -t ToolItemSkill          -o $out $asm
ilspycmd -t ToolItemToggleState    -o $out $asm
ilspycmd -t AttackTypes            -o $out $asm
ilspycmd -t DamageTag              -o $out $asm
ilspycmd -t TagDamageTaker         -o $out $asm
ilspycmd -t TagDamager             -o $out $asm
ilspycmd -t DamageTagInfo          -o $out $asm
ilspycmd -t SilkSpool              -o $out $asm
ilspycmd -t NailAttackBase         -o $out $asm
ilspycmd -t DashStabNailAttack     -o $out $asm
ilspycmd -t HeroWispLantern        -o $out $asm
ilspycmd -t TeamCherry.SharedUtils.MinMaxFloat -o $out "C:\Program Files (x86)\Steam\steamapps\common\Hollow Knight Silksong\Hollow Knight Silksong_Data\Managed\TeamCherry.SharedUtils.dll"
```

## 关键结论（E1）

- `HitInstance.RepresentingTool`：工具命中可直接识别来源工具，无需探针。
- `HealthManager.Hit(HitInstance)` → `TakeDamage(HitInstance)` → `ApplyDamageScaling(HitInstance)`：工具伤害缩放链；原版用 `PlayerData.ToolKitUpgrades` 缩放工具伤害。
- `DamageEnemies.DoDamage`：工具命中倍率 `1 + ToolKitUpgrades * Gameplay.ToolKitDamageIncrease`。
- `ToolItemManager.GetToolStorageAmount(ToolItem)`：弹药容量唯一读取点（含工具袋/壳囊）。
- `ToolItem.ReplenishUsageMultiplier`：补弹成本系数（非虚 getter，可整体 Postfix）。
- `ToolItemBasic / ToolItemLerpStates / ToolItemStates / ToolItemToggleState.Usage.ThrowCooldown`：抛掷冷却来源；`ToolItemSkill` 继承 `ToolItemBasic`，`ToolItemStatesLiquid` 继承 `ToolItemStates`。
- `ToolItemManager.ReportBoundAttackToolUsed(AttackToolBinding)`：工具使用事件入口（HeroController.ThrowTool → DidUseAttackTool / ToolItem.CustomUsage 调用）。
- `HeroController.DoMossToolHit`：德鲁伊之眼/双瞳绿丝球入口（`SilkSpool.SetMossState(state, count)`）。
- `HeroController.UseLavaBell` / `TakeFrostDamage` / `AddFrost` / `SetFrostAmount`：熔岩钟冷却与寒冷 debuff 入口。
- `DamageTag.OnHit` → `HealthManager.ApplyTagDamage`：中毒等 tag 伤害结算（`DamageTagInstance.amount`）。
- `TagDamageTaker.AddDamageTagToStack` + `DamageTagInfo.HitsLeft`：中毒叠加时间入口。
- `NailAttackBase.OnSlashStarting`：长爪命中框缩放入口（`LongNeedleMultiplier`/`longNeedleScale`）。
- `HeroWispLantern.SpawnWispsRoutine`：灵火提灯召唤器（`wispSpawnCooldown` + `TakeSilk(Wisp)`）。
- `HeroController.CurrentNailChargeTime/CurrentNailChargeBeginTime`：蓄力时间入口（针徽）。
- `PlayerData.SilkSkillCost`：丝技能消耗入口（蚤母卵）。
- `Gameplay.WandererCritMultiplier`：暴击倍率入口（罗盘）。

## 文件

| 文件 | 内容 |
|---|---|
| `HitInstance.decompiled.cs` | 命中实例结构（RepresentingTool/DamageDealt/AttackType 等） |
| `DamageEnemies.decompiled.cs` | 玩家伤害组件（工具倍率、暴击、猎人连击等） |
| `HealthManager.decompiled.cs` | 敌人生效伤害链（Hit/TakeDamage/ApplyDamageScaling） |
| `ToolItemBasic.decompiled.cs` | 基础工具（Usage getter） |
| `ToolItemLerpStates.decompiled.cs` | 插值状态工具（Usage getter） |
| `ToolItemStates.decompiled.cs` | 状态工具（Usage getter，Liquid 继承） |
| `ToolItemStatesLiquid.decompiled.cs` | 液体工具（补弹/瓶数） |
| `ToolItemSkill.decompiled.cs` | 技能工具（继承 ToolItemBasic） |
| `ToolItemToggleState.decompiled.cs` | 开关状态工具（Usage getter） |
| `AttackTypes.decompiled.cs` | AttackTypes 枚举 |
| `DamageTag.decompiled.cs` | tag 伤害（中毒/灼烧/闪电等） |
| `TagDamageTaker.decompiled.cs` | 敌人 tag 栈（刷新/叠加/移除） |
| `TagDamager.decompiled.cs` | tag 施放组件 |
| `DamageTagInfo.decompiled.cs` | tag 栈实例（HitsLeft/Stacked） |
| `SilkSpool.decompiled.cs` | 丝线轴（SetMossState 绿丝球） |
| `NailAttackBase.decompiled.cs` | 普攻/蓄力命中框缩放（长爪） |
| `DashStabNailAttack.decompiled.cs` | 冲刺斩攻击子类 |
| `HeroWispLantern.decompiled.cs` | 灵火提灯召唤器 |
| `TeamCherry.SharedUtils.MinMaxFloat.decompiled.cs` | MinMaxFloat（提灯冷却区间，来源 TeamCherry.SharedUtils.dll） |

相关旧反编译：`工具/反编译-2026-08-09_游戏类型反编译资料/`（ToolItem/ToolItemManager/PlayerData/GlobalSettings.Gameplay）。
