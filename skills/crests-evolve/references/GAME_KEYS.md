# 游戏 Key 与绑定注册表

核对日期：2026-08-02。本文把“仓库中实际出现的标识”“外部 API”“尚未验证候选”分开记录。

## 1. 状态标记

- **E0**：上传源码/当前架构直接使用。
- **E1**：必须由本机反编译或运行探针确认后填写。
- **E2**：官方框架/API 文档。
- **U**：候选，不能作为唯一硬绑定。
- **CUSTOM**：本 Mod 自己定义的稳定 Key。

## 2. 插件与配置 Key

| Key | 当前值 | 状态 | 用途 |
|---|---:|---|---|
| Plugin GUID | `local.crestsevolve` | CUSTOM | Harmony owner、BepInEx 插件身份 |
| Plugin Name | `CrestsEvolve` | CUSTOM | 显示名 |
| General.Enabled | `true` | CUSTOM | 总开关 |
| Debug.TraceEvents | `false` | CUSTOM | 事件追踪 |
| CrestQuickSwitch.Enabled | `true` | CUSTOM | 快捷切换开关 |
| CrestQuickSwitch.LongPressThresholdSeconds | `0.20` | CUSTOM | 长按判定 |
| CrestQuickSwitch.SpecialPressThresholdSeconds | `3.0` | CUSTOM | 无方向特殊切换 |
| CrestQuickSwitch.CooldownSeconds | `0.30` | CUSTOM | 切换冷却 |
| CrestQuickSwitch.SwapInvulnerabilitySeconds | `0.10` | CUSTOM | 切换保护 |
| CrestQuickSwitch.DashSettleFrames | `3` | CUSTOM | 冲刺结束稳定帧 |
| CrestQuickSwitch.PostSwapRecoveryFrames | `2` | CUSTOM | 冲刺切换后恢复帧 |
| CrestQuickSwitch.QueenCrestId | `Yen` | CUSTOM/U | 自定义丝母/女王纹章 ID；注册端必须一致 |
| CrestQuickSwitch.MainActionCandidates | `taunt,ringTaunt,quickMap,dreamNail,inventory,cast` | U | 原生 Action 候选 |
| CrestQuickSwitch.ReplenishAllCrestsAtBench | `false` | CUSTOM | 旧兼容行为，正式版应由虚拟库存替代 |
| CrestQuickSwitch.VerboseLogging | `false` | CUSTOM | 限频诊断 |

## 3. 游戏类型与成员（来自上传源码）

下表只证明旧/当前源码引用过这些名称。发布前应升级为 E1，记录本机完整签名。

| 逻辑用途 | 标识 | 状态 | 约束/风险 |
|---|---|---|---|
| 玩家单例 | `HeroController.instance` | E0 | 场景/复活后可能更换实例，不能永久缓存 |
| 玩家数据 | `HeroController.playerData` | E0 | 只允许 GameInterop 访问 |
| 当前纹章 | `PlayerData.CurrentCrestID` | E0 | 应由统一 CrestChanged 事件同步 |
| 丝线 | `PlayerData.silk` | E0 | 直接写会绕过事件/钳制；迁移到 IGameApi |
| 重置纹章状态 | `HeroController.ResetAllCrestState()` | E0 | 高风险，只能由切换事务调用 |
| 查找纹章 | `ToolItemManager.GetCrestByName(string)` | E0 | 目标可能未解锁/隐藏/不存在 |
| 装备纹章 | `ToolItemManager.SetEquippedCrest(string)` | E0 | 必须配合通知和状态事务 |
| 装备变化通知 | `ToolItemManager.SendEquippedChangedEvent(bool)` | E0 | 参数语义需 E1 确认 |
| 工具补给 | `ToolItemManager.TryReplenishTools(bool, ReplenishMethod)` | E0 | 坐椅子遍历临时切纹章风险高 |
| 纹章类型 | `ToolCrest` | E0 | `name/IsUnlocked/IsHidden` 在源码中使用 |

## 4. 原版/自定义纹章 Key

| 概念 | 当前访问方式 | 状态 |
|---|---|---|
| 建筑师/工具大师 | `Gameplay.ToolmasterCrest.name` | E0 |
| 丝母/女王 | 配置 `QueenCrestId = Yen` | CUSTOM/U |
| 萨满/法术 | `Gameplay.SpellCrest.name` | E0 |
| 猎手 | `Gameplay.HunterCrest`, `HunterCrest2`, `HunterCrest3` | E0 |
| 收割者 | `Gameplay.ReaperCrest.name` | E0 |
| 野兽/战士 | `Gameplay.WarriorCrest.name` | E0；中文概念映射需项目统一 |
| 漫游者 | `Gameplay.WandererCrest.name` | E0 |
| 女巫 | `Gameplay.WitchCrest.name` | E0 |
| 诅咒 | `Gameplay.CursedCrest.name` | E0 |
| 无披风/特殊 | `Gameplay.CloaklessCrest.name` | E0 |

### 快捷切换默认映射

```text
上短按: Toolmaster     上长按: Queen/Silk Mother
下短按: Spell          下长按: Hunter best unlocked
左短按: Reaper         左长按: Warrior/Beast
右短按: Wanderer       右长按: Witch
无方向长按 3 秒: Cursed <-> Cloakless
```

这只是当前产品设计，不是游戏固定规则。应通过配置或数据表表达，避免写死在输入类。

## 5. 原生输入 Key

### 5.1 访问链候选

| 层级 | 候选 | 状态 |
|---|---|---|
| 玩家输入处理器 | `HeroController.inputHandler` / `InputHandler` | E0/U |
| 全局输入处理器 | `InputHandler.Instance` / `instance` | U |
| 动作集合 | `inputActions` / `InputActions` / `actions` / `Actions` | E0/U |

### 5.2 Action 状态成员

| 语义 | 候选 | 证据 |
|---|---|---|
| 当前按住 | `IsPressed` / `isPressed` | E0，且符合 InControl E2 API |
| 本帧按下 | `WasPressed` / `wasPressed` | E0，且符合 InControl E2 API |
| 本帧释放 | `WasReleased` / `wasReleased` | E0，且符合 InControl E2 API |

### 5.3 动作名称候选

| 用途 | 候选 | 状态 |
|---|---|---|
| 主修饰键 | `taunt`, `ringTaunt`, `quickMap`, `dreamNail`, `inventory`, `cast` | U |
| 上 | `up`, `moveUp`, `verticalUp`, `menuUp` | U |
| 下 | `down`, `moveDown`, `verticalDown`, `menuDown` | U |
| 左 | `left`, `moveLeft`, `horizontalLeft`, `menuLeft` | U |
| 右 | `right`, `moveRight`, `horizontalRight`, `menuRight` | U |
| 移动向量 | `moveVector`, `movement`, `move`, `directionVector` | U |
| 向量值 | `Vector`, `Value`, `RawValue`, `Direction`; 或 `ReadValue/GetValue/GetVector()` | U |

必须输出实际 ActionSet 成员并升级到 E1。不得使用 `KeyboardBindingCache`、`PlayerPrefs KeyUp`、`Input.GetAxisRaw("Horizontal")` 代替游戏 Action。

## 6. Hero 状态和方法候选

| 用途 | 候选 | 状态 | 说明 |
|---|---|---|---|
| 状态容器 | `cState`, `CState`, `heroState` | E0/U | 类型本身需记录 |
| 攻击 | `attacking` | E0 |
| 上攻击 | `upAttacking` | E0 |
| 下攻击 | `downAttacking` | E0 |
| 蓄力 | `nailCharging`, `chargingAttack` | E0/U |
| 冲刺 | `dashing`, `isDashing` | E0/U |
| 后冲 | `backDashing`, `isBackDashing` | E0/U |
| 可控制 | `canControl` | E0 |
| 接受输入 | `acceptingInput` | E0 |
| 控制权被收回 | `controlRelinquished` | E0 |
| 冲刺刺反弹 | `isDashStabBouncing` | E0 |
| 加无敌 | `AddInvincibleTime(float)` | E0 |
| 无敌计时器 | `invincibleTimer` | E0 |
| 重置攻击冲刺 | `ResetAttacksDash()` | E0 |
| 重置攻击 | `ResetAttacks(bool)` | E0 |
| 结束冲刺 | `CancelDash/StopDash/EndDash/DashEnd/ResetDash` | U |

禁止仅因为候选方法存在就同时调用全部方法。E1 探针需确认每个方法副作用，正式实现只调用最小充分集合。

## 7. 物理 Key

| 语义 | API | 状态 |
|---|---|---|
| 玩家 2D 刚体 | `hero.GetComponent<Rigidbody2D>()` | E0 |
| Unity 6 速度 | `Rigidbody2D.linearVelocity` | E2/E0 候选 |
| 旧版速度 | `Rigidbody2D.velocity` | E2/E0 兼容候选 |

冲刺软锁修复只归零水平分量并保留 Y：`new Vector2(0, old.y)`。但在移动平台、击退、风场等场景可能不应归零；必须只对“冲刺来源的换纹章事务”执行，并纳入回归测试。

## 8. 架构逻辑绑定 ID

当前 `game-bindings.json` 已定义：

```text
player.attack.resolved
enemy.damage.resolved
player.damage.before
player.damage.after
player.heal.request
player.heal.resolved
player.silk.get
player.silk.spend
player.crest.changed
enemy.killed
player.bench.rested
player.died
scene.changed
tool.catalog.list
tool.lookup
tool.data.get
tool.data.set
tool.replenish
```

建议补齐：

```text
player.crest.get
player.crest.set
player.control.can_accept
player.dash.active
player.dash.cancel
enemy.damage.before
enemy.damage.after
tool.use.request
tool.use.resolved
ui.health.project
ui.silk.project
```

逻辑 ID 稳定，真实方法候选可随游戏版本变化。

## 9. 事件与来源标签

### 事件

```text
AttackResolved
EnemyDamageResolved
PlayerDamageBefore / PlayerDamageAfter
HealRequested / HealResolved
SilkChanged
CrestChanged
EnemyKilled
BenchRested
PlayerDied
SceneChanged
ToolEquipsChanged
```

### 推荐 SourceTag 命名

```text
crest.hunter.normal
crest.hunter.super-rage
crest.reaper.fire-passive
crest.witch.dash
skill.guardian-sword-wave
tool.sting-shard
additional.explosion
system.crest-switch
system.silk-shield
```

规则：小写、点分层级、稳定、不包含本地化文本。追加伤害必须有 `additional.*` 或明确来源，并携带 `ReenterPipeline`。

## 10. Feature ID 前缀

| 前缀 | 模块 |
|---|---|
| HUN | 猎手 |
| REA | 收割者 |
| WAN | 漫游者 |
| BEA | 野兽 |
| WIT | 女巫 |
| ARC | 建筑师 |
| SHA | 萨满 |
| MOT | 丝母纹章 |
| CUR | 诅咒纹章 |
| USE | 无用之人 |
| EXP | 后续修复/扩展 |
| ULT | 大招/强化槽 |

Feature ID 永不复用。需求修改保留旧 ID 状态并新增 ID。

## 11. 当前必须保持未知的 Key

以下信息在上传文档中没有得到实际签名支持，Agent 不得自行填写：

- 攻击开始、Hitbox 生成链（已确认敌人伤害入口 `HealthManager.Hit/TakeDamage/ApplyDamageScaling` 与针击结算 `NailHitEnemy`，但攻击对象/命中框生成链未全量确认）。
- 各工具 2/3 级具体效果（框架已留 `ToolDefinition.Level2Effect/Level3Effect`，待填写）。
- 野兽强化触发 FSM/状态（剩余时间字段已确认，触发时机待探针）。
- 骰子格挡/暴击概率的真实伤害管线来源（当前为配置默认值）。
- 每个技能的 FSM、状态、事件、变量和原版资源路径。

拿不到 E1 证据时，生成探针，不得用名字相近的第一个方法代替。

## 12. 外部包核对表（2026-08-02）

| 包 | 核对版本 | 作用 | 注意 |
|---|---:|---|---|
| BepInExPack Silksong | 5.4.2304 | Loader/runtime | 项目 PackageReference 与运行时包版本不是同一命名方式 |
| Needleforge | 0.9.0 | Crest/Tool/动作集 | 公开说明称红色投射工具仍有限制；先做适配层 |
| FsmUtil | 0.3.17 | FSM 编辑 | BepInDependency GUID 需按包文档 |
| SilksongPrepatcher | 1.4.0 | PlayerData Get/Set 投影 | 适合临时值，不把临时状态写进存档 |
| UnityHelper | 1.2.0 | Unity 对象辅助 | 是否硬依赖由实际用量决定 |
| AssetHelper | 1.3.2 | 加载原版资源 | 当前依赖包含 MonoDetour BepInEx 5 与 I18N |

每次发布前重新核对，不自动升级。

## 13. HUD/状态图标/被动工具 Key（2026-08-10）

| 逻辑用途 | 实际成员/路径 | 类型 | 签名/说明 | 状态 | 证据 |
|---|---|---|---|---|---|
| 野兽强化剩余时间 | `HeroController.WarriorState.RageEffectTimeLeft` | 属性/字段 | `WarriorCrestStateInfo`（float 秒，另有 RageHealTimeLeft） | E1 | `工具/反编译-2026-08-10_HUD工具UI/` + `查证笔记.md` |
| 普攻缩放入口 | `NailAttackBase.OnSlashStarting()` | 方法 | `public virtual void`；设 `transform.localScale`（视觉+PolygonCollider） | E1 | 同上 |
| 工具佩戴查询 | `ToolItemManager.IsToolEquipped(string)` | 静态方法 | 当前纹章/额外槽佩戴判断 | E1 | 同上 |
| HUD 工具行 | `_GameCameras/HudCamera/In-game/Anchor TL/Hud Canvas Offset/Hud Canvas/Tool Icons` | 对象路径 | 子物体 `Tool Icon U/N/D`（3 个 ToolHudIcon） | E1（运行期探针） | `LogOutput.log` |
| 行自动排布 | `TransformLayoutGrid` / `TransformLayout.OnTransformChildrenChanged` | 组件 | 子物体增删/显隐自动重排，itemOffset 实测 1.20 | E1 | 反编译 |
| 圆环图标模板 | `RadialHudIcon`（icon/radialImage/radialImageBg）与 `ToolHudIcon` | 类字段 | 中心 SpriteRenderer + 双 Image 圆环；缩放 HUD 1.4 / 背包回退 0.7 | E1 | 反编译 |
| 装备变化事件 | `EventRegister "TOOL EQUIPS CHANGED" / "POST TOOL EQUIPS CHANGED" / "TOOLS APPEAR"` | 事件字符串 | 工具行刷新信号 | E1 | 反编译 |
| 血量字段 | `PlayerData.health` / `PlayerData.maxHealth` | 字段 | 绑定 `player.health.get` / `player.maxhealth.get` | E1 | binding-report resolved |
| 技能键 | 原生 `inputActions` 的 `cast` | Action | 运行期探针已绑定 | E1 | LogOutput `[SkillSignal][probe]` |
| 敌人生效伤害事件 | `HealthManager.Hit(HitInstance)` → `TakeDamage(HitInstance)` → `ApplyDamageScaling(HitInstance)` | 方法 | 绑定 `enemy.damage.resolved`；挡格/免疫/0 伤害不经过 `ApplyDamageScaling` | E1 | 反编译 + `查证笔记.md` |
| 漫步者暴击强化资格 | `HeroController.get_IsWandererLucky` | 属性 getter | 原版 `!isMaggoted && WandererCrest.IsEquipped && silk>=9`；Postfix 在被动层数>0 时保持 true | E1 | 反编译 |
| 排队必暴 | `HeroController.WandererState.QueuedNextHitCritical` / `DamageEnemies.DoDamage` | 属性/方法 | 布尔幂等=连续拼刀不叠加；下一命中批次消费后自动清除 | E1 | 反编译 |
| 拼刀 | `HeroController.NailParry()` / `parriedAttack` | 方法/字段 | `parriedAttack = cState.attackCount`；`NailParryRecover` 依此判定恢复 | E1 | 反编译 |
| 攻速 getter | `HeroControllerConfig.AttackDuration/AttackRecoveryTime/AttackCooldownTime/QuickAttackCooldownTime` | 属性 getter | public virtual；漫步者 Postfix 除以 `1+0.06L` | E1 | 反编译 |
| 蓄力充能 getter | `HeroController.CurrentNailChargeTime/CurrentNailChargeBeginTime` | 属性 getter | 私有 getter；按 `NailChargeTimeQuickTool` 取常量 | E1 | 反编译 |
| 有效暴击率 | `Gameplay.WandererCritChance × HeroController.GetLuckModifier()` | 静态属性/方法 | 反编译默认字段 `wandererCritChance=1f`，真实值待运行探针；原版 LuckyDiceTool +0.1 | E1 | 反编译 + 探针待确认 |
| 蓝血加满 | `GameManager.AddBlueHealthQueued()` | 方法 | 生质液瓶加蓝；野兽/女巫自定义模式下重定向到 `TryAddBlueHealth`（8/8/99 上限） | E1 | 反编译 2026-08-11 |
| 等离子化入口 | `HeroController.HitMaxBlueHealth()` / `EnterLifebloodStateQuick()` / `QueueLifeBloodStateQuick()` | 方法 | 蓝血满 9 置 `IsInLifebloodState=true`、发 `OVERBLUE QUICK`；自定义模式阻断 | E1 | 反编译 2026-08-11 |
| 工具补充/恢复 | `ToolItem.SavedData` / `CollectFree(int)` / `ReloadSingle()` | 属性/方法 | 工具消耗/补充共同出口；储备缚丝恢复走 `CollectFree(1)` | E1 | 反编译 2026-08-11 |
| 蓝血值 | `PlayerData.healthBlue` | 字段 | 唯一蓝血值，标记红/绿仅为染色 | E1 | 反编译 2026-08-11 |

### 13.1 工具升级系统 Key（E1，2026-08-11）

反编译目录：`工具/反编译-2026-08-11_工具升级系统/`（同一 Assembly-CSharp.dll，SHA-256 `70713BB2...7114BB`）。

| 逻辑用途 | 实际成员/路径 | 类型 | 签名/说明 | 状态 | 证据 |
|---|---|---|---|---|---|
| 工具使用事件 | `ToolItemManager.ReportBoundAttackToolUsed(AttackToolBinding)` | 方法 | `public static void`；由 `HeroController.ThrowTool → DidUseAttackTool` 与 `ToolItem.CustomUsage` 调用 | E1 | 工具升级反编译 |
| 工具命中识别 | `HitInstance.RepresentingTool` | 字段 | `ToolItem`；工具投射物命中时非空 | E1 | 同上 |
| 工具伤害缩放链 | `HealthManager.Hit(HitInstance)` → `TakeDamage` → `ApplyDamageScaling` | 方法 | 原版用 `PlayerData.ToolKitUpgrades` 缩放工具伤害 | E1 | 同上 |
| 弹药容量 | `ToolItemManager.GetToolStorageAmount(ToolItem)` | 方法 | `public static int`；含 `ToolPouchUpgrades` 与壳囊加成 | E1 | 同上 |
| 补弹成本系数 | `ToolItem.ReplenishUsageMultiplier` | 属性 getter | `public float`，非虚 | E1 | 同上 |
| 抛掷冷却 | `ToolItemBasic/LerpStates/States/ToggleState.Usage.ThrowCooldown` | 属性 getter | `UsageOptions.ThrowCooldown`；`ToolItemSkill` 继承 Basic，`ToolItemStatesLiquid` 继承 States | E1 | 同上 |
| 原版工具升级存档 | `PlayerData.ToolKitUpgrades` | 字段 | int；只读参考，本 Mod 不写 | E1 | 同上 |

### 13.2 前 5 蓝工具等级/白槽效果 Key（E1，2026-08-11）

| 逻辑用途 | 实际成员/路径 | 类型 | 签名/说明 | 状态 | 证据 |
|---|---|---|---|---|---|
| 德鲁伊绿丝球 | `HeroController.DoMossToolHit` / `SilkSpool.SetMossState(state, count)` | 方法 | 受击生成绿色丝球；count=绿球数 | E1 | 工具升级反编译 |
| 熔岩钟 | `HeroController.TakeDamage` / `UseLavaBell` / `TakeFrostDamage` / `AddFrost` / `SetFrostAmount` | 方法 | 火焰/岩浆减伤、冷却、寒冷 debuff | E1 | 同上 |
| 护佑钟 | `HeroController.WillDoBellBindHit` / `HealthManager.Hit(HitInstance).RepresentingTool` | 方法/字段 | 治疗护盾与护盾伤害识别 | E1 | 同上 |
| 花芯囊中毒 | `DamageTag.OnHit` → `HealthManager.ApplyTagDamage`；`TagDamageTaker.AddDamageTagToStack` + `DamageTagInfo.HitsLeft` | 方法/字段 | 中毒伤害与叠加时间 | E1 | 同上 |
| 白槽门控 | `ToolCrest.Slots[i].Type == WhiteType` + `ToolEquips.Slots[i].EquippedTool` | 字段 | 白槽特殊功能唯一门控 | E1 | 同上 |

### 13.3 蓝黄工具 20–24 号效果 Key（E1，2026-08-11）

| 逻辑用途 | 实际成员/路径 | 类型 | 签名/说明 | 状态 | 证据 |
|---|---|---|---|---|---|
| 长爪命中框 | `NailAttackBase.OnSlashStarting` / `Gameplay.LongNeedleMultiplier` | 方法/属性 | 普攻/蓄力命中框缩放入口 | E1 | 工具升级反编译 |
| 长爪基础缩放 | `NailAttackBase.scale` | 字段 | OnSlashStarting 每次用该基础值重算 localScale；升级倍率必须缓存此字段而非上一刀残留的 localScale | E1 | 工具升级反编译/NailAttackBase.decompiled.cs 31/154 |
| 灵火提灯 | `HeroWispLantern.OnEquipsChanged` / `SpawnWispsRoutine` / `wispSpawnCooldown`；`HeroController.TakeSilk(Wisp)` | 方法/字段 | 召唤间隔与白槽免丝 | E1 | 同上 |
| 蚤母卵 | `PlayerData.SilkSkillCost` | 属性 getter | 丝技能消耗（满血门控） | E1 | 同上 |
| 针徽 | `HeroController.CurrentNailChargeTime/CurrentNailChargeBeginTime`；`SilkGain(HitInstance)` | 属性/方法 | 蓄力时间与蓄力回丝 | E1 | 同上 |
| 罗盘暴击 | `Gameplay.WandererCritMultiplier` | 静态属性 getter | 暴击倍率入口 | E1 | 同上 |
| 罗盘串色 | `InventoryToolCrestSlot.Type` / `InventoryItemToolManager.CrestHasSlot` | 方法 | 蓝↔黄互装 UI/校验 | E1 | 同上 |

### 13.4 蓝黄工具 18/19 号效果 Key（E1，2026-08-11）

| 逻辑用途 | 实际成员/路径 | 类型 | 签名/说明 | 状态 | 证据 |
|---|---|---|---|---|---|
| 速射索连投 | `HeroController.ThrowTool(bool)` / `queuedAutoThrowTool` | 方法/字段 | 手动+自动投掷链 | E1 | 工具升级反编译 |
| 跳蚤蜜酿时长 | `HeroController.ActivateQuickening()` / `quickeningTimeLeft` | 方法/字段 | Flea Brew Burst → ActivateQuickening 写入 `quickeningTimeLeft`；白槽速射索按 n 放大 | E1 | 白槽与速射索/HeroController.cs |
| 燧石板时长 | `HeroNailImbuement.SetElement()` / `imbuementTimeLeft` | 方法/字段 | SetElement 写入 `imbuementTimeLeft`；GameAdjustments 同挂点 | E3/U | 本地 GameAdjustments 源码；本机反编译待补 |
| 生质液瓶加蓝 | `EventRegister "ADD BLUE HEALTH" / "ADD PURPLE HEALTH"` | 事件 | 生质液瓶 FSM 发事件，Blue Health Control 消费；白槽速射索补发 n-1 次 | E1 | HEALTH-001 FSM dump |
| 纯净花环免疫 | `HeroController.AddToMaggotCharmTimer` / `DidMaggotCharmHit` / `PlayerData.MaggotCharmHits` | 方法/字段 | 感染计数入口 | E1 | 同上 |
| 纯净花环修复 | `HeroController.ResetMaggotCharm` / `EventRegister "MAGGOT CHECK"` | 方法/事件 | 花环归零修复 | E1 | 同上 |

### 13.5 蓝黄工具 16/17 号效果 Key（E1，2026-08-11）

| 逻辑用途 | 实际成员/路径 | 类型 | 签名/说明 | 状态 | 证据 |
|---|---|---|---|---|---|
| 撬赃钩偷取 | `HealthManager.DoStealHit` / `HeroStealEnemyCurrency`（Crest Attacks FSM） | 方法/FSM 动作 | Clawline 第三段偷取入口 | E1 | 工具升级反编译 + FSM dump |
| 撬赃钩免丝 | `HeroController.cState.whipLashing` / `TakeSilk` | 字段/方法 | Clawline 状态判定 | E1 | 同上 |
| 伏特丝加成 | `Gameplay.ZapDamageMult` | 静态属性 getter | 丝技能主伤害倍率 | E1 | 同上 |

### 13.6 多重缚丝器效果 Key（E1，2026-08-11）

| 逻辑用途 | 实际成员/路径 | 类型 | 签名/说明 | 状态 | 证据 |
|---|---|---|---|---|---|
| 分段治疗 | `Hero_Hornet | Bind / Spell Control` FSM：`Multi Bind` / `Witch Bind` | FSM 状态 | Heal Amount / Bind Amount / Bind Time / ConvertBoolToInt trueValue | E1 | 工具升级反编译 + FSM dump |
| 野兽/女巫治疗上限 | `HeroController.GetRageModeHealCap` / `GetWitchHealCap` | 方法 | `Gameplay.MultibindTool.IsEquipped ? 4 : 3`（等级2/3 扩展为 6/8） | E1 | 同上 |

### 13.7 蓝黄工具 8–11 号效果 Key（E1，2026-08-11）

| 逻辑用途 | 实际成员/路径 | 类型 | 签名/说明 | 状态 | 证据 |
|---|---|---|---|---|---|
| 织光仪再生 | `PlayerData.CurrentSilkRegenMax` / `Gameplay.WhiteRingSilkRegenTimeMultiplier` / `SilkSpool.SetRegen` | 属性/方法 | 再生上限、再生时长、再生重置 | E1 | 工具升级反编译 |
| 锯齿环 | `Gameplay.BrollySpikeTool` / `BrollySpikeObject_dj` / `HealthManager.Hit` | 方法/字段 | 双跳旋转斩击与伤害/回丝 | E1（命中识别 U） | 同上 |
| 注丝套针 | Bind FSM `Quick Bind?`：`FloatMultiply Bind Time` | FSM 动作 | Bind 时长因子 | E1 | FSM dump |
| 丝轴延展器 | `PlayerData.CurrentSilkMax` / `Gameplay.SpoolExtenderSilk` | 属性/字段 | 丝线上限加成 | E1 | 工具升级反编译 |

### 13.8 蓝黄工具 13–15 效果 Key（2026-08-11）

| 逻辑用途 | 实际成员/路径 | 类型 | 签名/说明 | 状态 | 证据 |
|---|---|---|---|---|---|
| 爪镜闪光伤害 | `HealthManager.Hit` / `hero_dazzle_flash` | 方法/对象 | 治疗/受伤触发闪光与伤害 | E1（命中识别 U） | 工具升级反编译 + FSM dump |
| 记忆晶石 | `Revenge Crystal Hornet / Spikes` FSM | FSM | 受击生成冰像/爆炸 | E1 对象存在；0.53.0 自建生成器接线，地址 key U 待本机验证 | FSM dump（生成挂载点缺失，`RevengeCrystalSpawner` 直接加载 prefab）；完整记录 `工具/反编译-2026-08-12_记忆晶石FSM/README.md` |

### 13.9 工具 12 修复 Key（E1，2026-08-11）

| 逻辑用途 | 实际成员/路径 | 类型 | 签名/说明 | 状态 | 证据 |
|---|---|---|---|---|---|
| 储备缚丝白槽恢复 | `ReserveBindHudDriver.OnEnemyKilled` + `ToolItem.CollectFree(1)` | 方法 | 白槽击杀真正恢复 AmountLeft | E1 | 工具升级反编译 + 本仓库实现 |

### 13.10 蓝黄工具 25–27 号效果 Key（2026-08-11）

| 逻辑用途 | 实际成员/路径 | 类型 | 签名/说明 | 状态 | 证据 |
|---|---|---|---|---|---|
| 碎壳挂坠碎片 | `PlayerData.AddShards` / `HealthManager.SpawnCurrency` | 方法 | 碎片价值与即时获取 | E1（白槽即时=实现层） | 工具升级反编译 |
| 磁石胸针念珠 | `HeroController.AddGeo` | 方法 | 念珠价值倍率（全部获取） | E1（白槽吸引碎片待证据） | 同上 |
| 负重环带 | `HeroController.GetMaxFallVelocity` / `Gameplay.WeightedAnkletDmgKnockbackMult/DmgInvulnMult` / `TakeDamage` | 方法/属性 | 下落/击退/无敌/二伤转一伤 | E1（Barnak/Groal 待证据） | 同上 |

### 13.11 蓝黄工具 28–30 号效果 Key（2026-08-11）
| 逻辑用途 | 实际成员/路径 | 类型 | 签名/说明 | 状态 | 证据 |
|---|---|---|---|---|---|
| 棘刺手环出伤/受击 | `Gameplay.BarbedWireDamageDealtMultiplier/DamageTakenMultiplier` | 属性 | 出伤 L2/L3=1.5/2.0；受击 L2/L3=3.0/5.0，白槽=1.0（用户确认严格读法） | E1 | 工具升级系统 + 生命血HUD与FSM 反编译 |
| 亡虫囊死亡保留/茧内 | `Gameplay.DeadPurseHoldPercent` / `HeroController.CocoonBroken(bool,bool)` | 属性/方法 | 保留 0.75/0.99；L3 茧内最少 1 颗在取回时修正（geo−1、pool=1） | E1（取回时修正 U） | 生命血HUD与FSM 反编译 |
| 亡虫囊白槽自动修复 | `ToolItem.SavedData` setter / `CollectFree(int)` | 属性/方法 | AmountLeft 1→0 时免费修满，跳过 Reserve Bind | E1 | 反编译-2026-08-09/ToolItem.decompiled.cs |
| 壳囊齿轮蜂上限 | `ToolItemManager.GetToolStorageAmount` | 方法 | `Cogwork Flier`/`Cogfly` 8/12 | E3/U | ItemChanger + 反编译 |
| 壳囊白槽固定成本 | `Gameplay.ToolReplenishCost` / `ToolItem.ReplenishUsageMultiplier` | 属性 | 白槽时=1，每工具完整补充/重制 1 碎片 | E1 | 反编译-2026-08-09/ToolItemManager.decompiled.cs |

### 13.12 蓝黄工具 31–36 号效果 Key（2026-08-11）
| 逻辑用途 | 实际成员/路径 | 类型 | 签名/说明 | 状态 | 证据 |
|---|---|---|---|---|---|
| 磁石骰格挡 | `HeroController.GetLuckyDiceShieldThreshold` / `luckyDiceShieldedHits` / `TakeDamage` | 方法/字段 | L2=4/20、L3=8/40；白槽成功格挡不重置 | E1 | HeroController 反编译 |
| 磁石骰任意纹章暴击 | `HeroController.IsWandererLucky` / `Gameplay.WandererCritChance` / `GetLuckModifier()` | 属性/方法 | 4/8%，漫游者+9丝线 6/10% | E1（竖琴视觉 U 侧效应） | 同上 |
| 磁石骰/胸针加速 | `CurrencyObjectBase.OnToolEquipsUpdated` / `Getter()` / `magnetStartDelay` / `magnetAttractDelay` / `magnetStartMoveDuration` | 方法/字段 | L2 延迟×0.5、L3 归零 | E1 | ilspycmd CurrencyObjectBase |
| 磁石胸针白槽碎片 | `CurrencyObjectBase.MagnetToolIsEquipped()` / `ShellShard` | 方法/类 | 白槽 Rosary Magnet 时吸引碎片 | E1/E3 | ilspycmd + Truinto |
| 迅捷脊锁/登极握爪无敌 | `HeroController.HeroDashPressed()` / `Update()`（wallClinging 转变）/ `HeroInvincibilitySource` | 方法/属性 | 使用/上墙瞬间 0.2/0.5s 无敌 | E1 | HeroController 反编译 |
| 迅捷脊锁白槽 | `Hero_Hornet | Spell Control` FSM `Take Control` → `RelinquishControlNotVelocity()` | FSM Action | 白槽禁用该调用，治疗时可移动 | E1 | hud-fsms-all.txt |
| 蛛丝弦 | `Gameplay.MusicianCharmNeedolinRangeMult` / `MusicianCharmSilkDrainTimeMult` | 属性 | L2=1.5/2.0、L3=2.0/4.0；白槽免丝待证据 | E1 getter/U 消费链 | GlobalSettings 反编译 |
| 丝速脚环 | `Hero_Hornet | Sprint` / `Init` FSM `ConvertDoubleBoolToFloat`；`CheatManager.IsSilkDrainDisabled` | FSM Action/属性 | Sprint ×2.0/×2.5、Scuttle ×1.54/×1.81；白槽免丝 | E1 | hud-fsms-all.txt |
| 窃贼印记 | `Gameplay.ThiefCharmGeoSmallIncrease/MedIncrease/LargeIncrease` / `ThiefCharmGeoLoss` / `ThiefCharmGeoLossLooseChance` | 属性 | 掉落加成与白槽免损 | E1 | HealthManager/HeroController 反编译 |

## 14. 亡怒/输入/碎面甲/血量上限 Key（MCP 反编译，2026-08-11）

> 证据目录：`工具/反编译-2026-08-11_亡怒输入与状态MCP/`；`Assembly-CSharp.dll` SHA-256 `70713BB2...7114BB`，MVID `d16b7df8836a4f5694711c32983a4eee`。

| 逻辑用途 | 实际成员/路径 | 类型 | 签名/说明 | 状态 | 证据 |
|---|---|---|---|---|---|
| 输入动作集 | `InputHandler.inputActions` | `HeroActions` | 动作集类型；Up/Down/Left/Right/MoveVector/Cast/QuickCast 等 | E1 | MCP 反编译 |
| 治疗/缚丝键 | `HeroActions.Cast` | `PlayerAction` | `HeroActionButton.CAST -> inputActions.Cast`；`ListenForCast` FSM 消费 | E1（静态） | 同上 |
| 狂暴状态 | `HeroController.WarriorState` | `WarriorCrestStateInfo` | `IsInRageMode/RageEffectTimeLeft/RageHealTimeLeft/RageModeHealCount/LastHealAttack` | E1 | 同上 |
| 狂暴回血配额 | `HeroController.GetRageModeHealCap()` | 方法 | 返回 3；`Gameplay.MultibindTool.IsEquipped` 时 4 | E1 | 同上 |
| 狂暴窗口语义 | `WarriorCrestStateInfo.RageHealTimeLeft` | 字段 | 进入 = `WarriorRageDuration + WarriorRageGraceTime`；到 0 重置整个狂暴，**不是回血配额** | E1 | 同上 |
| 狂暴伤害倍率 | `Gameplay.WarriorDamageMultiplier` | 属性 | `DamageEnemies.DoDamage` 对 Nail 攻击生效并置 `HitInstance.RageHit` | E1 | 同上 |
| 狂暴计时配置 | `Gameplay.WarriorRageDuration/WarriorRageGraceTime/WarriorRageHitAddTimePerHit/WarriorRageDamagedRemoveTime` | 属性 | float / IReadOnlyList<float> | E1 | 同上 |
| 狂暴攻速 | `HeroControllerConfigWarrior.rageAttackDuration/RecoveryTime/CooldownTime/QuickAttackCooldownTime` | 字段 | float | E1 | 同上 |
| 碎面甲 | `Gameplay.FracturedMaskTool` | 属性 | `ToolItem`；完好 = `IsEquipped && SavedData.AmountLeft > 0` | E1 | 同上 |
| 碎面甲损坏 | `ToolItemsData.Data.AmountLeft` | 字段 | `PlayerData.TakeHealth` 中 `allowFracturedMaskBreak` 置 0 | E1 | 同上 |
| 最大血量投影目标 | `PlayerData.maxHealth` / `maxHealthBase` | 字段 | int；`CurrentMaxHealth` 叠加 BossSequence Bound | E1 | 同上 |
| 蓝血 | `PlayerData.healthBlue` / `BlueHealth.ActiveCount` | 字段/属性 | int | E1 | 同上 |
| 加蓝血 | `GameManager.AddBlueHealthQueued()` | 方法 | `public void`；每次 +1，`QueuedBlueHealth + healthBlue >= 9` 触发等离子化 | E1 | 查证笔记 1.30 / 生命血反编译 |
| 紫血标识 | `blue_health_display.Is Poison` | FSM 变量 | `BlueHealth.CheckPoison` 读取；true=毒血/紫血（花芯囊 Pimpilo + 等离子药瓶） | E1 | 查证笔记 1.30 / BlueHealth 反编译 |
| 猎手连击数值 | `Gameplay.HunterComboHits/HunterComboDamageMult/HunterCombo2Hits/HunterCombo2DamageMult/HunterCombo2ExtraHits/HunterCombo2ExtraDamageMult/HunterCombo2DamageExtraScale` | 属性 | int/float/Vector2 | E1 | 同上 |

## 15. Key 审计补充（2026-08-11）

证据目录：`工具/反编译-2026-08-11_Key审计/` + `工具/反编译-2026-08-11_亡怒输入与状态MCP/`；`Assembly-CSharp.dll` SHA-256 `70713BB2...7114BB`。

| 逻辑用途 | 实际成员/路径 | 类型 | 签名/说明 | 状态 | 证据 |
|---|---|---|---|---|---|
| 冲刺输入动作 | `HeroActions.Dash` | `PlayerAction` | `InputHandler.Instance.inputActions.Dash`；`HeroActionButton.DASH -> Dash` | E1 | MCP 摘录（memberId `...:04000C60:F`） |
| 输入处理器 | `InputHandler.Instance` / `InputHandler.inputActions` | `ManagerSingleton<InputHandler>` / 公开字段 | `inputActions` 为 public 字段 | E1 | Key审计/InputHandler.decompiled.cs |
| 长按冲刺跑 | `HeroController.cState.isSprinting/dashing` | 字段 | 与 `Dash.IsPressed` 组合 | E1 | 生命血HUD与FSM/HeroController.decompiled.cs |
| 敌人最后一次命中 | `HealthManager.lastHitInstance` | 私有字段 `HitInstance` | 法术击杀判定依据 | E1 | 工具升级系统/HealthManager.decompiled.cs |
| 工具剩余量 | `ToolItemsData.Data.AmountLeft` | public int | 工具存档剩余量 | E1 | Key审计/ToolItemsData.decompiled.cs |
| 液体系补液 | `ToolItemLiquidsData.Data.RefillsLeft/SeenEmptyState/UsedExtra` | public 字段 | Flea Brew/生质液瓶 refills | E1 | Key审计/ToolItemLiquidsData.decompiled.cs |
| 液体系补满入口 | `ToolItemStatesLiquid.RefillRefills(bool)` / `TakeLiquid(int,bool)` | 方法 | 无直接上 Buff API；Buff 触发链 U | E1/U | 工具升级系统/ToolItemStatesLiquid.decompiled.cs |
| 蓄力斩冲刺阶段无敌 | 无 vanilla 成员 | — | 保持对象名 `Charge Slash` + 0.35s 租约近似 | U | 工具升级系统/NailAttackBase.decompiled.cs |

## 16. 白槽/速射索修复补充（反编译，2026-08-11，0.43.0）

证据目录：`工具/反编译-2026-08-11_白槽与速射索/`；`Assembly-CSharp.dll` SHA-256 `70713BB2...7114BB`。

| 逻辑用途 | 实际成员/路径 | 类型 | 签名/说明 | 状态 | 证据 |
|---|---|---|---|---|---|
| 白槽空槽选工具 | `InventoryItemToolManager.StartSelection(InventoryToolCrestSlot)` | 方法 | 原版只列出 `toolItem.ToolType == slot.Type`；补丁允许蓝/黄/白 | E1 | InventoryItemToolManager.cs 836 |
| 白槽确认装备 | `InventoryItemToolManager.EndSelection(InventoryItemTool)` | 方法 | 原版要求 `SelectedSlot.Type == tool.ToolType`；补丁对白槽放行 | E1 | 同上 862 |
| 白槽导航判定 | `InventoryToolCrestSlot.IsSlotInvalid(ToolItemType, InventoryToolCrestSlot)` | 方法 | 原版仅同类型有效；补丁让白槽对蓝/黄/白不判无效 | E1 | InventoryToolCrestSlot.cs 716 |
| 速射索自动链 | `HeroController.ThrowTool(bool)` / `willThrowTool` / `queuedAutoThrowTool` | 方法/字段 | 自动投掷尾部清空两者；升级连投需在 Postfix 重新写回 `willThrowTool` | E1 | HeroController.cs 3583/3764 |
| 工具页切换纹章 | `InventoryToolCrestList.SetCurrentCrest(InventoryToolCrest, bool, bool)` | 方法 | 工具页选择/切换纹章时调用；诊断补丁在此打印 ToolEquips | E1 | InventoryToolCrestList.cs 389 |
| 工具页加载槽位 | `InventoryToolCrest.GetEquippedForSlots()` | 方法 | 把纹章存档工具装入 UI 槽位；诊断补丁在此打印 ToolEquips | E1 | InventoryToolCrest.cs 301 |
