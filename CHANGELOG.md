# Changelog

## 0.58.9-revenge-spacing-0-1s-and-remove-probes - 2026-08-12

- 受伤额外冰雕间距由 0.3 秒改回 0.1 秒（`WaitForSeconds(0.1f)`）。
- 移除本次调试加入的全部探针日志：`[RevengeL23][probe]`（enter/postfix/actual/special damage）与 `[RevengeCrystalWhiteSlot][probe]`；保留静态字段血量门控逻辑。
- 验证：`dotnet test` 704 通过 / 0 失败；契约校验 PASSED（4 个既有警告）；已构建部署。

## 0.58.8-revenge-damage-postfix-state-and-0-3s-spacing - 2026-08-12

- 修复受伤补足 postfix 一直不生效：日志显示 `enter method=TakeDamage` 正常但 `actual damage` 从未输出，根因是 Harmony `__state` 未从前缀传到后缀，血量门控恒成立提前 return。改为静态字段 `_revengeHealthBefore` 记录受伤前血量，并在 postfix 入口加探针日志。
- 受伤额外冰雕间距由 6 帧改为 0.3 秒（`WaitForSeconds(0.3f)`），降低同帧密集生成造成的冲突概率。
- 验证：`dotnet test` 704 通过 / 0 失败；契约校验 PASSED（4 个既有警告）；已构建部署。

## 0.58.7-revenge-group-limit-and-special-damage - 2026-08-12

- 修复 `SpawnQueueGroup.groupLimit` 从未抬到 3：改为优先从 `Resources.FindObjectsOfTypeAll<SpawnQueueGroup>()` 和已加载 AssetBundle 中直接 `LoadAsset` 获取组对象（不再依赖会重复报错的 `LoadFromFile`），对每个实例写 `groupLimit=3`；场景切换后重置标志，下次 spawn 重新抬高。
- 修复伤害补足在 `DoSpecialDamage`（尖刺/酸液/冰冻等）路径不触发：新增 `RevengeCrystalSpecialDamagePostfix`，不做“实际掉血”门控（对齐原版无条件发 `HERO DAMAGED EXTRA`）；`TakeDamage` 路径保留血量门控。
- 受伤补丁前缀增加入口探针（`[RevengeL23][probe] enter method=...`），区分“补丁未触发”与“门控 return”；prefab 解析改为 Addressables → 运行时对象 → bundle，消除 `localpoolprefabs` 重复加载报错。
- 验证：`dotnet test` 704 通过 / 0 失败；契约校验 PASSED（4 个既有警告）；已构建部署。

## 0.58.6-revenge-damage-paths-hud-timing-bundle-fix - 2026-08-12

- 修复“受伤只生成 1 个冰雕”：受击补足不再以“白槽优先”跳过，白槽 L2/L3 受击同样补足；并新增 `HeroController.DoSpecialDamage` 补丁，覆盖尖刺/酸液/冰冻等不走 `TakeDamage` 的直接伤害路径（原版冰雕在这两条路径都会出现）。
- 修复 HUD 图标提前出现：`HudStatusIconHost` 的图标创建/显示门控到原生 `TOOLS APPEAR` 事件之后，每次从菜单进入游戏跟随原生 HUD 一起出现；宿主晚于事件创建时按原生工具图标是否已激活兜底。
- 修复 `SpawnQueueGroup.groupLimit` 抬不到 3：`RevengeCrystalSpawner` 改为先复用游戏/Addressables 已加载的同名 AssetBundle，不再重复 `LoadFromFile` 触发 “same files already loaded” 错误。
- 验证：`dotnet test` 通过；契约校验 PASSED（4 个既有警告）；已构建部署。

## 0.58.5-revenge-crystal-staggered-damage-spawns - 2026-08-12

- 受伤 L2/L3 额外冰雕改为交错生成：每个额外冰雕间隔 6 帧生成，避免同一帧全部堆在 Hero 位置。
- 新增 `RevengeCrystalStatueOffsetter`：冰雕出现动画结束后移到 Hero 附近不同偏移，避免多个雕像完全重叠。
- 白槽仍走即时 `Spawn(1)`，不受交错影响。
- 验证：`dotnet test` 703 通过 / 0 失败；契约校验 PASSED（4 个既有警告）；已构建部署。

## 0.58.4-revenge-crystal-limit-3-and-damage-spawner - 2026-08-12

- 冰雕共存上限从 16 改为 3（`SpawnQueueGroup.groupLimit=3`）。
- 受伤 L2/L3 移除“复制原版冰雕”方案，改回和白槽相同的 `RevengeCrystalSpawner.Spawn(extras)`：L2 补 1、L3 补 2，叠加原版第 1 个共 2/3 个。
- 删除 `RevengeCrystalClonePatch`、`RevengeCrystalCloneMarker`、`RevengeCrystalCloneOffsetter` 及对应 Harmony 注册。
- 白槽逻辑不变：完整 Bind 即触发，多重缚丝每段 1 个；超过 3 个时原版队列会把最早冰雕挤爆。
- 验证：`dotnet test` 703 通过 / 0 失败；契约校验 PASSED（4 个既有警告）；已构建部署。

## 0.58.3-revenge-crystal-clone-and-bind-trigger - 2026-08-12

- 白槽记忆晶石改为“完整 Bind 即触发”：不再要求实际回血 `Applied>0`，满血 Bind 也生成 1 个冰像；多重缚丝每一段治疗各触发 1 个。
- 受伤 L2/L3 改为复制原版第一个冰雕：新增 `RevengeCrystalClonePatch` 监听 `SpawnQueueGroup.AddSpawned`，在原版冰雕入队后下一帧复制 `count-1` 个额外冰雕；复制体带 `RevengeCrystalCloneMarker` 防递归，并带偏移组件避免多雕像完全重叠。
- `RevengeCrystalTakeDamagePostfix` 不再用 prefab 补额外冰雕；`SpawnQueueGroup.groupLimit` 抬到 16。
- 验证：`dotnet test` 703 通过 / 0 失败；契约校验 PASSED（4 个既有警告）。游戏内白槽多重 Bind 每段生成、L2/L3 受击复制待本机验证。

## 0.58.2-hud-icon-template-rollback - 2026-08-12

- 回退 0.58.0 的 HUD 图标“纯视觉壳”方案：`HudStatusIconHost` 不再对克隆体整树 `GetComponentsInChildren<MonoBehaviour>` 禁用/销毁——该操作会把圆环 `Image` 一并销毁，导致其它 HUD 图标的框全部消失。
- 恢复上一版克隆方式：克隆根上仅销毁 `ToolHudIcon`/`RadialHudSwitchModeSettings`/`EventRegister`/`EventResponder`，保留圆环 `Image` 与中心 SpriteRenderer；`CaptureNativeRing` 恢复直接引用原版 `ToolHudIcon` 模板（不再创建自有隐藏模板副本）。隐藏图标销毁不占位（0.55.0）与丝轴延展器 36 上限（0.58.0 ①）保留。
- 当前已知：克隆白框技能图标的复刻问题在回退后仍可能存在；后续需定位克隆体子树中具体改写中心贴图的组件，不再采用无差别销毁 MonoBehaviour 的兜底做法。
- 验证：`dotnet build` 0 警告 0 错误；`dotnet test` 702 通过 / 0 失败；契约 PASSED（4 个既有警告）；已部署。游戏内其它 HUD 图标框恢复情况待本机验证。

## 0.58.1-revenge-crystal-prefab-path-fix - 2026-08-12

- 修复记忆晶石冰像生成“日志已 spawn 但游戏内不生效”：`Revenge Crystal Hornet` 名字同时是 `spawnqueuegroups.bundle` 的 Spawn Queue Group 资产，按名字 Addressables 加载可能拿错对象。
- `RevengeCrystalSpawner` 改为：先按 `Assets/Prefabs/Heroes/Tools/Revenge Crystal Hornet.prefab` 加载并通过 FSM 特征校验（FSM 名 `FSM` + `Form Antic Pt`/`Enemy Damager` 变量）；失败再直接 `AssetBundle.LoadFromFile` 读 `localpoolprefabs_assets_shared.bundle`；最后才按唯一运行时对象名兜底。
- 生成后强制激活根节点并把 FSM 重置回 `Init Wait`，修复对象池复用停在 `Recycle` 导致“已 spawn 但游戏内无冰像”。
- `SpawnQueueGroup` 会在队列达到 `groupLimit` 时把最早冰像发 `SPAWN DEQUEUED` 挤爆；`RevengeCrystalSpawner` 首次生成前把 `Revenge Crystal Hornet` 组的 `groupLimit` 反射抬到 9，使多次触发的冰像能同时存在（单次动作仍最多 3 个）。
- 验证：`dotnet build` 0 警告 0 错误；`dotnet test` 702 通过 / 0 失败；契约 PASSED（4 个既有警告）。游戏内受击 1/2/3 冰像与白槽回血 1 冰像待本机验证。

## 0.58.0-spool-cap-36-and-ring-template-root-fix - 2026-08-12

- 丝轴延展器上限按 mod 设计改为 36（基础 9 + 加成最高 27）：`SilkMaxCapacity=36`，`SilkSpool.DrawSpool` 前缀按升级后上限绘制右端盖帽，丝线轴不再停留在基础 9。
- 根修 HUD 图标“蓝框/圆环贴图偶发消失”：`HudStatusIconHost` 原先直接引用原版 `ToolHudIcon` 作克隆模板，原版 HUD 会在装备变化时重建/销毁工具图标，模板一旦失效，克隆图标的圆环贴图就消失。现在首次捕获时创建自有的隐藏模板副本（`ownedTemplate`），后续克隆全部来自自有副本；克隆失败有自定义构建兜底，圆环贴图为空时使用自有 `RingSprite`。（该方案已在 0.58.2 回退）
- 根修“多余图标复刻中间白框技能 HUD、换技能时跟着变”：克隆体上残留的 `ToolHudIcon` 仍订阅静态 `BoundAttackToolUpdated`/`EventRegister` 事件，换技能/换纹章时会改写克隆体中心贴图。现在克隆后把整个克隆体的游戏逻辑组件全部移除（事件类 `DestroyImmediate`、动画类禁用后 `Destroy`），克隆体变为纯视觉壳，中心贴图只由我们的贴图服务控制。（该方案已在 0.58.2 回退）
- 验证：`dotnet build` 0 警告 0 错误；`dotnet test` 702 通过 / 0 失败；契约 PASSED（4 个既有警告）。

## 0.57.0-root-fixes-passive-icons-and-spool-ui - 2026-08-12

- 根修“卸下 Ionia 后 HUD 残留蓝色被动图标”：`CrestPassiveIconDriver` 不再读取同一次事件里可能滞后的静态 `PassivesActive`，改为直接查询被动工具（Ionia）佩戴状态；建筑师先攻（`architect.cycle`）/萨满奥术彗星（`shaman.cycle`）等蓝色计时图标在卸下 Ionia 后立即隐藏，HUD 宿主随即删除临时克隆图标。工具贴图映射经运行配置与日志核对无误（每个 `tool.*` key 都对应 `game:tool:<同名工具>`），并非贴图选择错误。
- 根修丝轴延展器右端消失：原版 `SilkSpool.DrawSpool` 只按 `CurrentSilkMaxBasic` 计算右端盖帽位置，不会跟随升级后的 `CurrentSilkMax`；新增 `DrawSpool` Prefix 把加成差值并入 `maxOffset`，丝线轴按升级后的实际上限绘制；丝线上限限制在原版容量 18（成就 `ALL_SILK_SPOOLS` 上限），避免超出设计范围。
- 验证：`dotnet build` 0 警告 0 错误；`dotnet test` 702 通过 / 0 失败（新增“被动工具卸下后隐藏全部图标”回归测试）；契约 PASSED（4 个既有警告）。

## 0.56.0-reserve-fractured-spool-caps - 2026-08-12

- 丝轴延展器：丝线上限钳制到原版丝线轴 UI 最大容量 18（成就 `ALL_SILK_SPOOLS` 按 `(silkMax-9)*2` 计到 18），修复升级过多时丝线轴右端盖帽跑出屏幕消失的问题。
- 储备缚丝与碎面甲统一为 3/6 语义：储备缚丝上限固定 6/6、初始 3/3（不再随工具等级变化），免费缚丝使用 -1、白槽击杀 +1（上限 6）、坐椅回 3；碎面甲同样固定初始 3/3、上限 6/6，破碎/击杀/坐椅逻辑不变。
- 强攻（`reaper.strong`）与黑暗收割（`beast.enhancement`）图标上限改为 24/24（默认、驱动与运行配置同步，备份 `.bak-0.56.0`）。
- 验证：`dotnet build` 0 警告 0 错误；`dotnet test` 701 通过 / 0 失败；契约 PASSED（4 个既有警告）。

## 0.55.0-hud-and-slot-fixes - 2026-08-12

- 亡怒 HUD：移除白色 10/10 圆环（`hunter.super-rage`/`wanderer.super-rage` 不再启动），亡怒统一为红色 `rage.fury`——未触发时隐藏、普通亡怒 0/1、亡怒plus 1/1。
- 不灭之握：固定 4/4——运行时旧配置残留 `UI.StatusIcons.witch.cycle Max=10`（备份 `.bak-0.55.0`），代码侧 `StatusIconBinder` 强制收敛为 4。
- 隐藏 HUD 图标不再占位：`HudStatusIconHost` 在图标变为隐藏时销毁其视图并从布局集合移除，可见图标不再被挤到后面（手动布局与 TransformLayoutGrid 网格模式都生效）。
- 绿血位置混乱：`RefreshBlueHealthHud` 在重建进行中不再清空/重启，只更新目标；当前重建结束后合并到最终目标并统一清空重建，避免快速多次染色时掩码位置错乱。
- 白色工具只能装白槽：新增 `InventoryItemToolManager.PlaceTool` 高优先级 Prefix，白色工具（Ionia 等）尝试放入蓝/黄/红槽时取消放置；白槽正常放置不受影响。
- 验证：`dotnet build` 0 警告 0 错误；`dotnet test` 702 通过 / 0 失败；契约 PASSED（4 个既有警告）；构建部署成功。

## 0.54.3-startup-crash-hotfix - 2026-08-12

- 修复 0.54.2 导致整个 Mod 不生效：`WhiteSlotToolFilterPatch.Configure` 用 `PropertyInfo.GetSetMethod()` 取 `SelectedSlot/EquipState` 的 setter，但游戏里这些属性是 `private set`，`GetSetMethod()` 返回 null 触发 NullReferenceException，直接中断 `ModBootstrap.Start()`（日志：`NullReferenceException ... WhiteSlotToolFilterPatch.Configure`）。已改为 `GetGetMethod(true)/GetSetMethod(true)` 包含非 public 访问器，并给 `Configure` 整体加 try/catch——即使某个反射访问器失败，也只禁用白槽相关功能，不再拖垮插件启动。
- 验证：`dotnet build` 0 警告 0 错误；`dotnet test` 702 通过 / 0 失败；契约 PASSED（4 个既有警告）；构建部署成功。

## 0.54.2-inventory-performance - 2026-08-12

- 修复打开装备面板掉帧：`WhiteSlotToolFilterPatch` 热路径（`Type` getter、`UpdateEquippedDisplay`、`RefreshTools`、`IsSlotInvalid`、Start/EndSelection）从 `FieldInfo.GetValue/PropertyInfo` 反射改为编译期 `AccessTools.FieldRef` 字段访问与类型化属性委托；`TypePostfix` 对非白槽且未启用罗盘互串直接返回，不再每次调用反射。
- 关闭调试遗留：运行时 `Debug.TraceEvents` 与 `Debug.ToolEquipsDiagnostics` 置为 false（原配置备份为 `local.crestsevolve.cfg.bak-0.54.1`），装备面板不再对 11 个纹章全量打印槽位诊断；新增启动 `[DebugFlags]` 提示，便于发现误开。
- 验证：`dotnet build` 0 警告 0 错误；`dotnet test` 702 通过 / 0 失败；契约 PASSED（4 个既有警告）；构建部署成功。

## 0.54.1-white-slot-hud-hotfix - 2026-08-12

- 修复 HUD 图标全乱：`InventoryToolCrestSlot.SetEquipped` Postfix 原先对非手动调用（背包初始化/换纹章显示）也会触发 `RefreshEquippedState` + `SendEquippedChangedEvent`，在装备状态半成品时反复重建 HUD 图标；现在仅 `isManual=true`（玩家手动放置/卸下）才刷新。
- 修复选中白槽后光标无法移动：移除我们自己重复的 `InventoryItemTool.GetNextSelectable` 后置补丁（含 Harmony 反向补丁），白槽跨区导航完全交给 Needleforge 原生 `MultiColorNav`（白槽 `ValidTypes` 已含 Blue/Yellow/White）；此前该补丁因 `TypePostfix` 悬停伪造从未执行，本次 `TypePostfix` 修复后才首次生效并导致卡死。
- 验证：`dotnet test` 702 通过 / 0 失败；契约 PASSED（4 个既有警告）；构建部署成功。

## 0.54.0-revenge-mask-moss-fixes - 2026-08-12

- 修复记忆晶石白槽不触发：根因是 Bind 治疗分类窗口在 `BindCompleted` 才打开，而 `AddHealth` 更早发生；`MarkedHealthBridge.Classify` 增加 Bind 进行中判定（`HeroController.cState.focusing/isBinding`，E1 反编译/反射证据），单次 Bind 回血现在能被识别为 `HealSourceKind.Bind`。记忆晶石白槽/L2-L3 增加 `[RevengeCrystalWhiteSlot][probe]`、`[RevengeL23][probe]` 与生成器日志，用于本机定位剩余门控。
- 修复碎面甲计数语义：HUD 数值=剩余可抗次数；充能 >1 时破碎 -1 并立即修复，充能 =1 时受击即破碎且不再修复，HUD 归 0 隐藏（`FracturedMaskState.OnBreak` + `FracturedMaskHudDriver.Write`）。
- 修复德鲁伊之眼/双瞳：L2/L3 第二次受击按每击丝球数转丝线（Tool1 2/4、Tool2 4/8），不再固定 1/2；白槽直给丝线（1/2）并清理残留绿球；佩戴判定改走 `WhiteToolSystem.IsEquippedAnywhere`，避免白槽缓存未刷新时整个分支被跳过。
- 修复白槽“偶尔只能在蓝区选择”：`WhiteSlotToolFilterPatch.TypePostfix` 原先在 SelectTool 导航期间用悬停工具伪造白槽 Type，导致 Needleforge 与自身的导航补丁都判定槽位为蓝/黄而失效；现在仅在非 SelectTool（浏览兼容槽位/PlaceTool）时使用悬停/手持类型，导航、高亮、置灰判定改读真实 `slotInfo.Type`；新增 `InventoryToolCrestSlot.SetEquipped` Postfix 统一刷新白槽装备缓存，覆盖 Needleforge 放置路径。
- 女巫绿血：根因与记忆晶石一致——单次 Bind 的 `AddHealth` 早于 `BindCompleted`，`HealSourceKind.Bind` 判定失败，女巫 Bind 溢出 + 生质液瓶不转绿血（野兽红血不要求 Bind 分类所以正常）；0.54.0 的 `cState.focusing/isBinding` 分类修复生效后转绿与染绿应恢复正常。
- 验证：`dotnet test` 702 通过 / 0 失败（更新碎面甲语义测试、新增 Moss 规则测试）；契约 PASSED（4 个既有警告）；构建部署成功。游戏内冰像生成、碎面甲计数、丝球转丝线待本机验证。

## 0.53.0-revenge-crystal-and-dazzle-white-slot - 2026-08-12

- 修复爪镜/双生爪镜白槽“受伤触发闪光”不生效：`DazzleWhiteTakeDamagePostfix` 原先在 `_takeDamageMethod` 赋值前注册，补丁从未挂载；改为在 blue-tool-effects 区块内本地解析 `HeroController.TakeDamage` 并注册（与记忆晶石受击补足补丁同块）。爪镜定义选择改走 `WhiteToolSystem.IsEquippedAnywhere`（升级版优先），白槽门控不变；闪光生成改走原版全局池 `ObjectPoolExtensions.Spawn`（E1）。
- 记忆晶石 L2/L3 接线：受击且实际掉血（前后 `health + healthBlue` 差）时按“原版 1 个 + 补足”生成额外冰像（L2 共 2 个、L3 共 3 个）；普通槽 + 有效等级≥2 生效，白槽优先不叠加。
- 记忆晶石白槽接线：Bind 治疗完成且实际回血（`HealSourceKind.Bind` + `Applied>0`）时生成 1 个冰像；坐椅/再生/被打断不触发；多重缚丝每段触发一次。
- 新增 `RevengeCrystalSpawner`（GameInterop 唯一生成器）：Addressables 反射加载 `Revenge Crystal Hornet`（FSM dump E1，地址 key U 待本机验证）→ 运行时唯一同名对象兜底；生成走原版对象池保证 `RecycleSelf` 回收；失败只禁用对应效果并限频日志。
- 验证：`dotnet test` 692 通过 / 0 失败（新增白槽驱动、L2/L3 规则、爪镜选择规则测试）；契约 PASSED（4 个既有警告）；构建部署成功。游戏内冰像出现/爆裂/回收、白槽回血触发、爪镜白槽闪光待本机验证。

## 0.52.0-marked-health-fsm-tint-overflow - 2026-08-12

- 修复红/绿血染色被原版 FSM 覆盖：`blue_health_display` 初始化在 `MarkActive/CheckPoison` 之后执行 `SetPoisonTintOverride`（`PoisonTintBase.SetPoisoned(false)` 把 sprite 重置回默认蓝）。新增 `SetPoisonTintOverride.OnEnter` Postfix，在原版重置后立即按当前纹章重新染色（野兽红/女巫绿，紫血跳过）。
- 修复“最多只能出现 1~2 个面罩”：`RefreshBlueHealthHud` 不再同步连发 N 个 `ADD QUEUED BLUE HEALTH`；新增 `BlueHealthHudRebuildDriver` 按原版 FSM 空闲周期逐格发送（等队列被消耗 → 等 `BlueHealth.ActiveCount` 增加 → 等一帧回 Idle → 发下一格），2 秒无进展告警并停止。
- 新增红/绿溢出累计：满 8 后多余的红/绿不再直接丢弃，`MarkedHealthService` 按 `RedOverflow/GreenOverflow` 分开记录；mod 自己的路径（溢出转换/被动直给）在 `TryAddBlueHealth` 累计，生质液瓶/原版 FSM 被上限挡掉的部分在 `GetConstantsValue` 的 `At Max?` 判定处累计（非紫血）；坐椅/死亡/换纹章清空，切场景保留。
- 探针：cap 覆盖、每次染色、溢出累计、逐格重建、FSM 丢弃判定均输出 `[MarkedHealth][probe]`；`BenchRested` 改为只在 `SetOnBench(false→true)` 边沿发布，消除日志刷屏。
- 验证：`dotnet test` 672 通过 / 0 失败（新增溢出累计与重建节奏状态机测试）；契约 PASSED（4 个既有警告）；构建部署成功。游戏内回归待进行。

## 0.51.1-quick-sling-white-slot-runtime-fix - 2026-08-12

- 修复白槽修饰不生效：`ThrowToolEndPostfix` 不再清掉待生效的倍率状态（原 `ThrowTool` 内部会先走 `CancelAttack → ThrowToolEnd`，导致跳蚤蜜酿/燧石板/生质液瓶的增强在 FSM 效果前被清空）；现在只在 `ActivateQuickeningPostfix`、`NailImbuementSetElementPostfix`、`OnToolUsed` 消费后清理。
- 修复 Quick Sling 门控：`ThrowToolPrefix/Postfix` 改为“原版佩戴 OR 白槽佩戴”判断，白槽下的速射索不再被 `Gameplay.QuickSlingTool.Status.IsEquipped` 缓存挡在门外。
- 修复白槽 HUD 不刷新：`WhiteSlotInstaller`、`WhiteUniversalSlotSync`、`WhiteSlotToolFilterPatch.EndSelectionPrefix` 写白槽后补发 `ToolItemManager.SendEquippedChangedEvent(true)`，HUD 立即重扫显示。
- 命名收敛：`QuickSlingWhiteExtraRules` → `QuickSlingWhiteSlotRules`，`QuickSlingWhiteExtras` → `QuickSlingWhiteSlotModifier`，不再使用“例外工具”概念。
- 移除验证用 `[QuickSling][white-slot]` 探针日志，保留功能逻辑。
- 修复长爪（Longneedle）连续挥刀攻击距离无限累乘：Prefix 改为缓存 `NailAttackBase.scale` 基础字段，不再缓存上一刀残留的 `transform.localScale`，每刀从同一原始尺寸按等级倍率计算。
- 验证：`dotnet test` 665 通过 / 0 失败；契约校验 PASSED（4 个既有警告）；构建部署成功。游戏内白槽 HUD、三工具 n=2/3/4 待本机验证。

## 0.51.0-marked-health-cleanup - 2026-08-12

- 按用户要求移除超级亡怒旧转换：删除 `SuperRageHealConversionDriver`；野兽 3:1 碎面甲修复次数、女巫 2:1 蓝血转换（含 99 上限）全部移除；野兽/女巫 `HandleHealRequest` 恢复 `Allow`，超级亡怒治疗走正常流程；`RageHealDecision.Consume`、`Rage.BeastSuperRageRepairCap` 一并删除。
- 红绿血系统整理：`MarkedHealthService` 删除碎面甲/女巫余数状态与 `TickSuperRage`；`MarkedHealthSnapshot` 去掉 `ShardRepairCount/ShardRepairRemainder`；`UiProjection`/`FracturedMaskHudDriver` 去掉超级亡怒覆盖；女巫蓝血上限固定 8。
- 修复治疗配对错位：`HealEvent` 增加 `MissingWhiteHealth`，`HeroController.AddHealth` Prefix 记录治疗前缺口、Postfix 用前后血量差算实际治疗量；`MarkedHealthFeature` 删除 pending 队列，被拦截/重建 HUD 触发的治疗不再污染下一次转换。
- 换纹章只改染色不改数量：进入野兽/女巫时按当前上限（8）钳制，离开时保留原蓝血数量交由 `BlueHealthTintBridge` 重染；坐椅/死亡不再重复清蓝（原版管理）。
- 探针：`MarkedHealthService.Diagnostic` + `MarkedHealthFeature` LogInfo 输出每次治疗/加蓝/换纹章的关键值；测试时配合 `Debug.TraceEvents=true`。
- 验证：`dotnet test` 664 通过 / 0 失败；契约校验 PASSED（4 个既有警告）；构建部署成功。游戏内红/绿血转换、换纹章染色、坐椅/死亡生命周期待本机验证。

## 0.50.0-quick-sling-white-extra-fix-and-white-cache-fixes - 2026-08-12

- 直接修复“使用等离子药瓶后角色贴图不再转身（倒着走）”：根因是旧速射索自定义连投链在投掷**液体/非抛掷工具**（等离子药瓶走 `ThrowTool` 的事件分支）时写入了 `queuedAutoThrowTool=true`；液体工具不会进入 `cState.isToolThrowing`，`HeroController.Update`（2050 行）永远不会触发自动补投来清掉该标记，于是 `CanTurn`（1413 行）恒为 false——角色能移动但不转身。修复：白槽修饰工具（燧石板/跳蚤酿造/等离子药瓶）改为**单次动作增强**（`QuickSlingWhiteSlotRules`：燧石板/跳蚤酿造按重投系数 n 延长持续时间，等离子药瓶一次动作 +n 蓝血/紫血，n=2/3/4），不再进入连投链、不写 `queuedAutoThrowTool`；连投只保留给普通红工具（L2=3、L3=4）。药瓶的额外蓝血/紫血改为**原子补加**（自定义模式 `RedirectAddBlueHealth(amount)`、非自定义 `GameManager.AddBlueHealthQueued()` 排队），不再重复发送 `ADD BLUE HEALTH` 事件（药瓶是使用型工具，不吃多重释放）。未使用任何每帧兜底/哨兵方案。
- 修复“蓝/黄工具装入白槽后 HUD 变白但白槽特殊功能不生效”：白槽数据在安装/换纹章同步/白槽装备路径直接写 `PlayerData.ToolEquips`，未刷新 `ToolItemManager.toolCache`；功能层 `Gameplay.XXXTool.Status.IsEquipped` 走缓存会拿到过期 false。现在 `WhiteSlotInstaller`、`WhiteUniversalSlotSync`、`WhiteSlotToolFilterPatch.EndSelectionPrefix` 在写白槽后调用 `ToolItemManager.RefreshEquippedState()`（E1 反编译 `ToolItemManager.RefreshEquippedState/ClearToolCache`）。
- 修复“选中白槽后光标只能在蓝区、去不了黄区/白区”：白槽自定义颜色在 Needleforge 里登记 `ColorData.ValidTypes = Blue/Yellow/White`（`NeedleforgeAdapter.TryAddWhiteToolColor`），让 Needleforge 原生 `MultiSlotNav`/`HighlightTools` 把蓝/黄工具识别为白槽兼容项；白工具本身仍只进白槽（蓝/黄槽走原版类型校验，不受 ValidTypes 放行）。
- 验证：`dotnet test` 670 通过 / 0 失败；契约校验 PASSED（4 个既有警告）；`tools/build.ps1` 构建部署成功。游戏内复现与回归（等离子药瓶后转身、白槽导航与功能触发、三例外工具 n=2/3/4）待本机验证。

## 0.49.0-white-slot-hud-indicator - 2026-08-12

- 修复蓝/黄工具装入白槽后 HUD 不显示、不变白：`ToolEquipIconDriver` 新增白槽佩戴判定，蓝/黄工具只要在当前纹章白槽中就在 HUD 显示（等级 1 也显示），并强制白色圆环/图标（与专属变白同色）。
- 白槽特殊功能门控不变（仍走 `WhiteToolSystem.IsEquippedInWhiteSlot`），本次只补齐 HUD 视觉指示，便于确认白槽功能已生效。
- 验证：`dotnet test` 649 通过 / 0 失败；契约校验 PASSED（4 个既有警告）；`tools/build.ps1` 构建部署成功。

## 0.48.0-tool-equips-diagnostics - 2026-08-11

- 新增只读诊断：`Debug.ToolEquipsDiagnostics=false`（默认关闭）开启后，快捷切换前/后、工具页切换纹章、工具页加载槽位时输出每个纹章的 `ToolEquips.Slots` 快照。
- 新增 `ToolEquipsSnapshot`：纯字符串格式化 + “槽位数量超长/同一工具重复”告警，不改任何存档数据。
- 新增 Harmony 诊断补丁：`InventoryToolCrestList.SetCurrentCrest` 与 `InventoryToolCrest.GetEquippedForSlots` Postfix，用于定位“蓝黄工具并集”写入点。
- 新增绑定 `inventory.crest.set-current` / `inventory.crest.load-slots` 并同步 Key 注册表。
- 验证：`dotnet test` 648 通过 / 0 失败；契约校验 PASSED（4 个既有警告）；`tools/build.ps1` 构建部署成功。

## 0.47.0-white-tool-header-icon - 2026-08-11

- 白色工具分类标题图标：注册 White 色后通过 Needleforge 原生 `ColorData.header` 设置背包工具面板分类标题贴图（`assets/19-240px-Runes_Reforged.png` → 插件 `Textures/19.png`）。此前新颜色标题由 `InventoryCloning.AddHeaders` 在 `InventoryItemToolManager.OnValidate` 克隆 `listSectionHeaders[1]`（Blue）且未设 header 时保持蓝色（E2：Needleforge 0.9.0 源码；E1：反编译 `InventoryItemToolManager.Awake→OnValidate`）。贴图缺失时降级为蓝色标题并告警。标题渲染尺寸（PPU=240，1.0 世界单位宽）待游戏内验证。
- 验证：`dotnet test` 全绿；契约校验 PASSED（4 个既有警告）；`tools/build.ps1` 构建部署成功。

## 0.46.0-white-slot-ionia-hud-fixes - 2026-08-11

- 修复佩戴艾欧尼亚后被动不生效：Ionia/亡者之怒等白色工具佩戴判定统一走 `WhiteToolSystem.IsEquippedAnywhere`（原版 `IsToolEquipped` + 白槽 `EquippedTool` 兜底），并同步用于工具 HUD 佩戴查询。
- 修复选中白槽后光标卡在工具区：补 `InventoryItemToolManager.RefreshTools` 高亮（蓝/黄区段点亮）、`InventoryItemTool.UpdateEquippedDisplay` 图标不灰、`InventoryItemTool.GetNextSelectable` 跨蓝/黄/白工具导航三个补丁。
- 火刀 HUD 暂不注册/不显示：`reaper.fireblade` 从状态图标目录移除，`ReaperPassive` 不再启动 FireBladeDriver（代码保留待后续启用），不再占位挤动丛刃图标。
- 修复 Ionia 偶尔占两个白槽：`WhiteSlotInstaller` 每次对齐后清理白槽重复工具（保留第一个）；`WhiteUniversalSlotSync` 改为按“第几个白槽”映射复制，并在复制前清空目标白槽，避免各纹章普通槽数量不同导致错位/重复。
- 验证：`dotnet test` 643 通过 / 0 失败；契约校验 PASSED（4 个既有警告）；`tools/build.ps1` 构建部署成功。

## 0.45.0-rage-plus-manual-gate-lifecycle - 2026-08-11

- 修复上+治疗进入亡怒plus后 HUD 血条上限不同步：`SetTemporaryMaxHealth` 写入 `PlayerData.maxHealth` 后立即发送 `EventRegisterEvents.HealthUpdate`，恢复原值时同样刷新。
- 亡怒plus 手动进入条件放宽：只要处于亡怒状态（1 滴血）按上+治疗即可进入；移除野兽“需碎面甲”、女巫“不得有碎面甲”等额外手动门槛。
- 亡怒plus 退出条件收紧：不再计时退出、不再因治疗回血/坐椅子/切场景/换纹章退出；只有死亡或脱下亡者之怒（`ResetReason.ToolGate`）才退出。超级亡怒持续时间保留为满值显示。
- 验证：`dotnet test` 643 通过 / 0 失败；契约校验 PASSED（4 个既有警告）；`tools/build.ps1` 构建部署成功。

## 0.44.0-dynamic-hud-max-stack - 2026-08-11

- HUD 图标内置数量改为动态上限：强攻/黑暗收割的 `Max` 随强化当前持续时间实时变化（`StatusIconLedger.SetMax`），像原版红色工具数量一样显示 当前值/当前上限。
- 强攻：初始上限=进入强化时的剩余秒（默认原版 10/10）；再次缚丝完成时叠加强化持续时间（新增 `Reaper.StrongAttack.StackDurationSeconds=7.0`，可配置），图标变为 17/17 等；强化状态受伤不打断；`ReaperStateAccessor` 增加额外时长叠加并在亡怒刷新时保留。
- 黑暗收割：图标上限改为当前强化持续时间（击杀 +4 秒后从初始上限增长，如 5/5→9/9）；击杀时长上限从 10 放宽到 99。
- 丛刃：保持“每 10 秒填满 3 层、攻速 +30%、每次普攻 -1 层、3 次后清空”的现有规则，本轮不修改。
- 验证：`dotnet test` 643 通过 / 0 失败；契约校验 PASSED（4 个既有警告）；`tools/build.ps1` 构建部署成功。

## 0.43.0-white-slot-quick-sling-hud - 2026-08-11

- 修复白槽无法装备蓝/黄工具：补 `InventoryItemToolManager.StartSelection/EndSelection` 与 `InventoryToolCrestSlot.IsSlotInvalid` 三个 Harmony 补丁，白槽可列出并确认蓝/黄/白工具；原 `Type` getter/CrestHasSlot 补丁保留。反编译证据落库 `工具/反编译-2026-08-11_白槽与速射索/`。
- 修复升级速射索不能连投：自动投掷结束后原版会清空 `willThrowTool`，现在 `ThrowToolPostfix` 在剩余次数 >1 时把同一工具重新写回 `willThrowTool` 再排队下一次自动投掷；等级2=3 次、等级3=4 次，白槽修饰工具保持单次动作。
- HUD 显隐修正：除计时器类被动（先攻/奥术彗星/掠食者/丛刃/电刑等）与亡怒外，所有当前值为 0 的状态图标在投影层强制隐藏；亡怒图标普通亡怒 0/1 可见、超级亡怒/亡怒plus 1/1 可见、未进入隐藏；`rage.fury` 默认启用。
- 白色工具 HUD：除亡者之怒外，虚空之心/蜂巢之血/国王之魂/编织者之歌/Ionia 均不再注册到 HUD 工具行。
- 验证：`dotnet test` 641 通过 / 0 失败；契约校验 PASSED（4 个既有警告）；`tools/build.ps1` 构建部署成功。

## 0.42.2-marked-health-hud - 2026-08-11

- 红/绿血视觉回归 0.35.x 方案：删除克隆面罩的 `MarkedHealthVisualHost`，新增 `BlueHealthTintBridge` 直接染原版 Blue Health 面罩（野兽红/女巫绿/其他原版蓝，紫血跳过）；`BlueHealth.MarkActive/CheckPoison` Postfix 即时染色，换纹章/切场景 `RefreshAll` 全量重染。
- 计算值与显示值同步：新增 `IGameApi.RefreshBlueHealthHud`，直接写 `healthBlue` 后立即重建原版面罩；`MarkedHealthService` 支持队列感知（`Snapshot`/上限按 `healthBlue + QueuedBlueHealth` 计算），女巫亡怒plus回血 2:1 改为批量转换，减少重复重建。
- 换纹章即更新 HUD：写血后自动刷新 HUD，换纹章/切场景自动重染红绿蓝；野兽/女巫切换的转池逻辑保持原规则。
- 女巫亡怒plus 超过 9 格：新增 `GetConstantsValuePrefix` 在自定义模式下把 `MAX_BLUE_HEALTH` 覆盖为 `MarkedHealthService.CurrentCap`（野兽/女巫 8、女巫亡怒plus 99），`RefreshBlueHealthHud` 不再截断 9 格，超过 9 的绿血面罩按原版间距继续排在后面；`QueueLifeBloodStateQuick/EnterLifebloodStateQuick/HitMaxBlueHealth` 继续阻断，9 格/满格均不进等离子状态。
- 验证：`dotnet test` 631 通过 / 0 失败；契约校验 PASSED（4 个既有警告）；`tools/build.ps1` 构建部署成功。

## 0.42.1-tool-hud-level-fix - 2026-08-11

- 工具等级模型修正：`ToolLevelService` 基础等级=1（L1=原版），`SetLevel` 钳制 1~3，`EffectiveLevel=clamp(基础+偏移,1,3)`；新增 `Changed` 事件，在 `SetLevel` 与全部偏移变更后触发。
- HUD 刷新链路：`ToolEquipIconDriver`/`FracturedMaskHudDriver`/`ReserveBindHudDriver` 订阅等级变化并即时刷新；`ToolUpgradeFeature.SetLevel` 改为绝对等级 1..3，双写 `ToolLevelService` 与 `ToolUpgradeService`（升级次数=level-1），重置同步清空。
- C1：`BrollyHitPrefix`/`DazzleHitPrefix` 专属倍率只在 `RepresentingTool==null` 时应用，避免与 `ToolUpgradePatches.HitDamagePrefix` 双乘。
- C2：`GetDamageMultiplier` 不再返回 `ClawlineDamageMultiplier`，撬赃钩第三段 ×2/×4 待探针（`artifacts/probes/TOOLS-C2/request.md`）。
- C3：`MultibindFsmPatch`/`QuickbindFsmPatch`/`SprintmasterFsmPatch` 增加“佩戴工具才生效”门控（`ToolLevelGate`）。
- C4：`SprintmasterFsmPatch` 同时改写 `oneTrueValue` 与 `bothTrueValue`，毒囊（Quickening-only）冲刺不再被误加速。
- C5/C6：ShellSatchel 白槽固定成本 1 与齿轮蜂绝对 8/12 优先于通用倍率，与 Harmony 注册顺序无关。
- C7：`DamageEnemies.DoDamage` 增加暴击窗口，`IsWandererLucky` 只在窗口内被磁石骰强制，HUD 竖琴不再误弹。
- C8：新增 `BellBindHitPrefix` 兜底识别（U）并生成探针（`artifacts/probes/TOOLS-C8/request.md`）。
- 验证：`dotnet test` 630 通过 / 0 失败；契约校验 PASSED（4 个既有警告）；`tools/build.ps1` 构建部署成功。

## 0.42.0-white-tool-split-rage-gate - 2026-08-11

- 普通纹章被动门控改回艾欧尼亚（`Passives.PassiveToolName=Ionia`）；新增 `Rage.ToolName=Fury of the Fallen` 与 `RageToolBridge`，亡者之怒只作为全部亡怒效果（普通亡怒 + 超级亡怒/亡怒plus）的门控。
- 所有 `IRageBehavior` 门控改为 `passives.X.Gate.IsActive && RageToolBridge.IsActive()`；`RageFeature` 订阅 `ToolEquipsChanged`，卸下亡者之怒时以新增 `ResetReason.ToolGate` 立即退出亡怒并恢复临时上限。
- 白色工具等级偏移扩展：虚空之心 → 蓝色工具 +1、蜂巢之血 → 黄色工具 +1；同色可与国王之魂/编织者之歌叠加（蓝/黄各最多 +2），有效等级 0~3 钳制，跨色互不影响。
- 删除挂在亡者之怒上的重复“无限叠伤”全套（`InfiniteStackOptions/State/Driver/Bridge/Patch`、`infinite.stack` 图标与 `InfiniteStack` 配置节、相关测试）；确认猎手亡怒plus（HUN-024/026 白圆环）为唯一叠伤实现。
- Ionia/亡者之怒/虚空之心/蜂巢之血描述与 `languages/zh.json`/`en.json` 同步；docs/03 更新被动门控、亡怒门控、SYS-TOOL-020 取消与 SYS-TOOL-023 白工具等级条目。
- 验证：`dotnet test` 594 通过 / 0 失败；契约校验 PASSED（4 个既有警告）；`tools/build.ps1` 构建部署成功。

## 0.41.0-ionia-passive-gate-fix - 2026-08-11

- 修复“佩戴艾欧尼亚但被动不生效”：`PatchBluePostfix/PatchBluePrefix` 固定按 `BlueToolEffectPatches` 查找补丁方法，而 `RageHealCapPostfix/WitchHealCapPostfix` 实际在 `MultibindFsmPatch`，`HarmonyMethod` 找不到方法直接抛异常中断 `ModBootstrap.Start`，导致 `GameEventPatches`（CrestChanged/ToolEquipsChanged）未安装，被动门控停在 `crest=unbound, active=False`。
- 修复：两处调用改传 `typeof(MultibindFsmPatch)`；`PatchBluePrefix/Postfix` 增加“补丁方法缺失/失败只告警跳过、不阻止插件启动”（符合“绑定失败只禁用相关 Feature”）。
- 顺带修复外部 WIP 编译错误：`ScuttleBindMovePatch` 改用 `FunctionCall.FunctionName`（E1）与 `FsmStateAction.Enabled`；`BlueToolEffectPatches.ScuttleHeroDashPressedPrefix` 改用 `InputHandler.Instance.inputActions`（E1）。
- 验证：`dotnet test` 601 通过 / 0 失败；契约校验 PASSED（4 个既有警告）；`tools/build.ps1` 构建部署成功。
- 测试准备：新增 `Debug.StatusIconSnapshotLogging=false`，把“状态图标完整快照”日志从 `TraceEvents` 拆出，测试时不再每帧写巨型快照日志（事件追踪仍可用），缓解此前观测到的卡顿。
- 菜单卡顿修复：`StatusIconTickRunner` 在无玩家/暂停时跳过全部 tick；`HudStatusIconHost` 改为“可见时才克隆图标、仅可见集合变化才重排”，避免 60 个隐藏原版图标克隆拖慢 HUD；`UiProjection` 日志并入 `Debug.StatusIconSnapshotLogging` 开关。

## 0.40.1-blue-tool-31-36 - 2026-08-11

- 蓝黄工具 31–36 号（磁石骰/迅捷脊锁/登极握爪/蛛丝弦/丝速脚环/窃贼印记）等级 2/3 + 白槽特殊功能接线：
  - 磁石骰：`GetLuckyDiceShieldThreshold` Postfix（L2=每次+4% 上限20%、L3=每次+8% 上限40%）；白槽 `TakeDamage` Prefix/Postfix 反射恢复 `luckyDiceShieldedHits`（成功格挡不重置）；任意纹章暴击 +4%/+8%（漫游者+9丝线再 +2%），经 `IsWandererLucky`/`WandererCritChance`/`GetLuckModifier` 三个 getter Postfix 实现；`MagnetiteDiceMagnetPatch` 加速磁石胸针（L2 延迟×0.5、L3 归零延迟与浮空时长）。
  - 迅捷脊锁：`HeroDashPressed` Prefix 使用瞬间 `HeroInvincibilitySource` 无敌 0.2/0.5s；白槽 `ScuttleBindMovePatch` 运行时禁用 Bind FSM `Take Control` 的 `RelinquishControlNotVelocity()`（治疗时可移动）。
  - 登极握爪：`HeroController.Update` Postfix 检测上墙瞬间授予 0.2/0.5s 无敌；白槽 45° 飞针无静态挂点，仅登记数据标待证据。
  - 蛛丝弦：`MusicianCharmNeedolinRangeMult`（1.5/2.0）与 `MusicianCharmSilkDrainTimeMult`（2.0/4.0）getter Postfix；白槽免丝无静态挂点，仅登记数据标待证据。
  - 丝速脚环：`SprintmasterFsmPatch` 运行时改 `Sprint`/`Init` FSM 的 `ConvertDoubleBoolToFloat`（Sprint ×2.0/×2.5、Scuttle ×1.54/×1.81，原版等比，用户确认）；白槽 `CheatManager.IsSilkDrainDisabled` getter Postfix（冲刺免丝，唯一消费点=Sprint Silk Usage FSM）。
  - 窃贼印记：三类掉落加成 getter Postfix（L2=0.8/0.6/0.4、L3=1.6/1.2/0.8）；白槽 `ThiefCharmGeoLoss`→MinMaxFloat(0,0) 且 `ThiefCharmGeoLossLooseChance`→0（受伤不丢钱，保留命中特效）。
  - 顺带补接工具 26：`CurrencyObjectBase.MagnetToolIsEquipped` Postfix 让白槽 Rosary Magnet 吸引 ShellShard（“吸引碎片”由待证据改为已接线）。
- `ToolEffectSpec` 新增 20 个字段并完成 Merge；六个工具文件登记 E/F/G 数据与文案；新增 6 组解析测试。
- 按用户约定本轮未编译/未生成 DLL，契约校验 PASSED；`dotnet test` 与 `tools/build.ps1` 待并行开发稳定后统一执行并部署。

## 0.40.0-beast-witch-architect-shaman-rage-plus - 2026-08-11

- 亡怒plus（超级亡怒）野兽 / 女巫 / 建筑师 / 萨满实现（xlsx 口径，入口用亡怒自带上+治疗/通用规则，红绿血上限保持现状 8）：
  - 共享系统：`IRageBehavior.CanManualSuperRage`（野兽/女巫覆盖，其余默认 true）、`RageHealDecision.Consume`（拦截治疗不刷新不退出）、`RageStateMachine/RageFeature` 透传与手动请求校验。
  - 野兽（BEA-022~024）：`BeastRageBehavior.CrestId` 修正为 `warrior`（E1 纹章 ID）；手动上+治疗需碎面甲装备且未破损；超级亡怒期间 `BeastRageDriver` 保持原版狂暴激活（双状态叠加，10 秒）；`MarkedHealthService` 新增 3:1 修复次数累计（上限 `Rage.BeastSuperRageRepairCap=6`）、缚丝 +1、破损消耗；`FracturedMaskHudDriver` 支持超级亡怒 6/6 红色覆盖显示。
  - 女巫（WIT-024~026）：通用自动/手动入口；冲刺命中回丝（`Rage.WitchDashSilkPerHit=1`）；Bind 范围/伤害超级亡怒 ×2（普通仍 ×1.5）；`MarkedHealthService` 2:1 回血转蓝血（上限 99）。
  - 建筑师（ARC-022）：工具命中像平 A 回 1 丝（`ArchitectSuperRageToolSilkPatch`）；不做 ×1.2 与齿轮蜂（用户确认）。
  - 萨满（SHA-022）：`PlayerData.SilkSkillCost` getter Postfix 减 1 丝、下限 0（`ShamanSuperRageSilkCostPatch`，与 Flea Charm 共存）。
  - 新增 `SuperRageHealConversionDriver` 统一接线治疗转换与缚丝 +1；`RageBalanceOptions` 新增 5 个字段并同步 `balance.example.json` 与校验。
  - 验证：`dotnet test` 595 通过 / 0 失败（新增手动门控、Consume 拦截、3:1/2:1 累计、修复消耗、野兽超级亡怒不解锁、萨满下限、配置校验）；契约 PASSED（4 个既有警告）；`tools/build.ps1` 构建部署。游戏内行为与数值探针待进行。

## 0.39.1-blue-tool-28-30 - 2026-08-11

- 蓝黄工具 28–30 号（棘刺手环/亡虫囊/壳囊）等级 2/3 + 白槽特殊功能接线：
  - 棘刺手环：`Gameplay.BarbedWireDamageDealtMultiplier` getter Postfix（L2=×1.5、L3=×2）；`Gameplay.BarbedWireDamageTakenMultiplier` getter Postfix（白槽=×1；L2=×3、L3=×5，按用户确认的“翻2倍/翻4倍”严格读法；L0/1 保持原版 ×2）。
  - 亡虫囊：`Gameplay.DeadPurseHoldPercent` getter Postfix（L2=0.75、L3=0.99）；`HeroController.CocoonBroken(bool,bool)` Prefix 实现 L3 茧内最少留 1 颗（取回时从持有念珠扣 1 补入茧池，总额守恒）；新增 `DeadPurseAutoRepairPatch`，白槽佩戴时任意工具用尽（AmountLeft 1→0）自动 `CollectFree` 修满，跳过 Reserve Bind。
  - 壳囊：`ToolItemManager.GetToolStorageAmount` 新增 Postfix，ShellSatchel 佩戴且等级≥2 时齿轮蜂上限 8/12（工具名 `Cogwork Flier`/`Cogfly`，E3/U）；白槽 `Gameplay.ToolReplenishCost`→1 且 `ToolItem.ReplenishUsageMultiplier`→1，每个工具完整补充/重制成本固定 1 碎片。
- `ToolEffectSpec` 新增 8 个字段并完成 Merge；三个工具文件登记 E/F/G 数据与文案；新增 3 个解析测试。
- 按用户约定本轮未编译/未生成 DLL，契约校验 PASSED；`dotnet test` 与 `tools/build.ps1` 待并行开发稳定后统一执行并部署。

## 0.39.0-wanderer-reaper-rage-plus - 2026-08-11

- 亡怒plus（超级亡怒）猎手 / 漫步者 / 收割者实现（门控沿用亡者之怒 + 通用规则：1血 + 上限1格 + 无碎面甲 + 无蓝血）：
  - 行为层：三个行为 `CanEnterSuperRage` 统一为 `亡者之怒门控 && RageRules.CanAutoSuperRage`；漫步者治疗键恢复 10 秒（xlsx 口径，替代旧“花 9 丝退出”），收割者治疗键放行；受击均不清空叠层。
  - 漫步者（WAN-021/022）：`WandererSuperRageCritPatch` 每 6 次命中 +2% 暴击率（近战/针刺作用域 U，封顶 100%，可注入随机数）；白色圆环 HUD 中心显示当前暴击率、外环剩余时间。
  - 收割者（REA-022/024/025）：`ReaperSuperRagePatch` 每个怪物第一刀必暴（按敌人实例记录、失效清空）且暴击在敌人位置生成燃爆（默认 = 暴击最终伤害 ×1.0、半径 3.0m，`[待实测]`；Explosion 跳过防链）；`ReaperSuperRageBindCritPatch` 缚丝完成充能下一击必暴（`QueuedNextHitCritical`）；REA-021/023 火刀联动与 REA-026 9 丝退出按用户确认不实现。
  - 猎手（HUN-026）：补白色圆环 HUD（中心 = `PlayerData.nailDamage + BonusCount×5`，外环剩余时间）；机制沿用 HUN-022~025。
  - HUD：新增 `RagePlusHudDriver` + `hunter.super-rage` / `wanderer.super-rage` 图标（max 10，默认白色）；`PlayerExplosionSpawner.SpawnAt` / `IGameApi.SpawnPlayerExplosionAt` 支持指定坐标燃爆。
  - 配置：`Rage` 新增 `WandererSuperRageCritPerBonus`（0.02）、`ReaperExplosionDamageMultiplier`（1.0）、`ReaperExplosionRadius`（3.0），同步 `balance.example.json` 与校验。
  - 验证：`dotnet test` 576 通过 / 0 失败（新增超级门控/治疗/受击、暴击判定与封顶、HUD 文本与刻度、配置校验）；契约 PASSED（4 个既有警告）；`tools/build.ps1` 构建部署。游戏内行为与燃爆数值/暴击作用域探针待进行。

## 0.38.1-blue-tool-25-27 - 2026-08-11

- 蓝黄工具 25–27 号（碎壳挂坠/磁石胸针/负重环带）等级 2/3 + 白槽特殊功能接线：
  - 碎壳挂坠：`PlayerData.AddShards` Prefix 碎片价值 ×2/×4；白槽在 `HealthManager.SpawnCurrency` 直接 `AddShards` 并跳过碎片实体生成；
  - 磁石胸针：`HeroController.AddGeo` Prefix 念珠价值 ×2/×4（全部获取）；白槽“吸引碎片”未静态定位，标待证据；
  - 负重环带：`GetMaxFallVelocity` Postfix（+52%/+78%）、`WeightedAnkletDmgKnockbackMult/DmgInvulnMult` getter Postfix（0.25/0 与 1.6/1.9）、`TakeDamage` Prefix 白槽二伤转一伤；Barnak/Groal 无对应类型，标待证据。
- `ToolEffectSpec` 新增 8 个字段并完成 Merge；三个工具文件登记 E/F/G 数据与文案。
- 按用户约定本轮未编译/未生成 DLL；契约校验 PASSED。

## 0.38.0-white-tool-color-split - 2026-08-11

- 国王之魂/编织者之歌等级投影拆分：国王之魂只让蓝色工具 +1 级，编织者之歌只让黄色工具 +1 级；两者同戴不再叠加为 +3。
- `ToolLevelService` 增加按工具偏移（`SetOffsetForTool/ClearOffsetForTool/ClearToolOffsets`），原有全局偏移（如猎手征服者）保持不变。
- 同步 Ionia/国王之魂/编织者之歌描述与 `languages/zh.json`/`en.json`；`WhiteCharmLevelDriver` 改为按 `BlueTools.All` / `YellowTools.All` 分别写入。

## 0.37.1-reserve-bind-fix - 2026-08-11

- 工具 12（储备缚丝）修复：白槽击败敌人后，除 HUD 充能 +1 外，现在会真正 `CollectFree(1)` 恢复原版工具 `AmountLeft`（`ReserveBindBridge.TryRepairTool` + `ReserveBindHudDriver.OnEnemyKilled`）。
- `ToolEffectSpec` 新增 `ReserveFreeBindCharges` / `ReserveWhiteKillRepair` 并登记到 `ReserveBindTool`（等级2/3=2/3 次、白槽击杀修复）；新增测试。
- 记忆晶石（15）继续核实：已补导 `herodynamic_assets_all` 与 `globalpoolprefabs_assets_all` bundle，仍未发现 `Revenge Crystal Hornet` 的外部 Spawn 挂载点；结论=生成器不在已导出 FSM/Assembly-CSharp 静态成员中，接线继续标“待证据”。
- 爪镜白槽触发改用 `HeroController.spellControl`（Bind FSM 字段）优先定位，回退 GetComponents。
- 按用户要求未编译/未生成 DLL；契约校验 PASSED。

## 0.37.0-witch-architect-shaman-rage - 2026-08-11

- 普通亡怒（第一阶段）女巫 / 建筑师 / 萨满实现（门控沿用亡者之怒 + 纹章 + 一格血）：
  - 女巫（WIT-020~023）：冲刺造成伤害（`WitchRageDashPatch` 挂 `HeroController.Dash` Postfix，默认=平A ×1.0，每段冲刺每敌人一次，扫掠半径 1.2 U）；锯齿环（Brolly Spike）可暴击（`Rage.WitchSawbladeCritChance=0.1`，只置 `CriticalHit`，原版按 WandererCritMultiplier 结算）；缚丝回血技能命中伤害 ×1.5 且命中框本地缩放 ×1.5（`WitchRageDamagePatch` + `WitchBindRangeScaler`，Damager/Tendril 启发式 U，退出还原）；下劈 ×1.5（Down+Slash/Spike 启发式）。
  - 建筑师（ARC-020 伤害部分）：所有工具伤害 ×1.75（`ArchitectRageDamagePatch`，`RepresentingTool` 非空的玩家伤害）；自动补给/齿轮蜂上限留后续。
  - 萨满（SHA-020/021）：剑气命中回 1 丝（`Rage.ShamanWaveSilkPerHit=1`，Wave/Rune 启发式 U，平A范围内自然叠加）；剑气/蓄力斩可暴击 10%（`Rage.ShamanCritChance=0.1`，Charge Slash 启发式）。
  - 三个新 `IRageBehavior`（CrestId：`witch`/`toolmaster`/`spell`，`CanEnterSuperRage=false`）；三个新静态桥；`RageBalanceOptions` 新增 6 个字段并同步 `balance.example.json`。
  - 顺带修复并行遗留语法错误：`BlueToolEffectPatches.cs` 的 `IsBrollyHit` 缺右括号/多一个 `}` 与 `Object.Instantiate` 二义性。
  - 验证：`dotnet test` 554 通过 / 0 失败；契约 PASSED（4 个既有警告）；主工程构建 0 警告 0 错误。游戏内行为与对象名探针待进行。

## 0.36.4-blue-tool-13-15 - 2026-08-11

- 爪镜/双生爪镜（13/14）：等级2/3 闪光伤害 ×2/×3（`HealthManager.Hit` Prefix，RepresentingTool 或 Source 名含 dazzle，U 启发式）；白槽受伤触发闪光（读 Bind FSM `Dazzle?` 的 `SetGameObject` prefab 变量后 Instantiate，U）。
- 记忆晶石（15）：数据已登记（等级2/3 生成 2/3 冰像、白槽回血触发）；生成 FSM（`Revenge Crystal Hornet`）的挂载点不在现有静态 dump 中，接线标记“待证据”，未实现。
- 工具 12（储备缚丝）核对：现有 0.36.1 实现覆盖等级 2/3 免费缚丝次数与坐椅恢复、白槽击杀 +1 充能；缺口=白槽击杀只加 HUD 充能、未真正 `CollectFree` 恢复原版工具，且未接入 `ToolEffectSpec` 数据模型。
- 按用户要求本轮未编译、未生成 DLL；代码与测试已写入，契约 PASSED，构建部署待并行稳定后统一执行。

## 0.36.3-blue-tool-8-11 - 2026-08-11

- 蓝黄工具 8–11 号（织光仪/锯齿环/注丝套针/丝轴延展器）等级 2/3 + 白槽特殊功能接线：
  - 织光仪：`PlayerData.CurrentSilkRegenMax` Postfix（再生上限 +2/+3）、`Gameplay.WhiteRingSilkRegenTimeMultiplier` Postfix（再生速度 1.70/2.05 倍）、`SilkSpool.SetRegen(0)` Prefix 白槽免重置；
  - 锯齿环：`HealthManager.Hit` Prefix/Postfix 按 Brolly 命中（RepresentingTool 或 Source 名启发式 U）×2/×3，白槽命中回 1 丝；
  - 注丝套针：`QuickbindFsmPatch` 修改 Bind FSM `Quick Bind?` 的 `FloatMultiply Bind Time`（0.2/0.1，白槽额外 ×0.6）；
  - 丝轴延展器：`PlayerData.CurrentSilkMax` Postfix（+6/+9，白槽 ×2）。
- `ToolEffectSpec` 新增 8 个字段并完成 Merge；4 个工具文件登记 E/F/G 数据与文案；`QuickbindValuesResolver` 提供时长因子映射。
- 按用户要求本轮未编译、未生成 DLL；代码与测试已写入，契约校验 PASSED，构建/部署待并行 agent 稳定后统一执行。

## 0.36.2-multibind - 2026-08-11

- 多重缚丝器（Multibind，工具 7）等级 2/3 + 白槽特殊功能接线：
  - `ToolEffectSpec` 新增 `MultibindSegmentCount/MultibindSegmentSeconds/MultibindHealPerSegment/MultibindWhiteHealPerSegment/MultibindBeastWitchHealCap`；`MultibindValuesResolver` 输出段数/每段治疗/段时长/野兽女巫上限（等级2=3段×0.6s×2格/上限6，等级3=4段×0.5s×2格/上限8，白槽每段3格）；
  - `MultibindFsmPatch`：运行时修改 `Hero_Hornet | Bind / Spell Control` FSM 的 `Multi Bind`（Heal Amount/Bind Amount/Bind Time）与 `Witch Bind`（ConvertBoolToInt trueValue），保存原值、等级回 0/卸载恢复；找不到 FSM 只禁用并告警；
  - `HeroController.GetRageModeHealCap/GetWitchHealCap` Postfix 按等级返回 6/8（等级1保持 4）。
- 验证：主工程 `dotnet build` 0 错误 0 警告、`dotnet test` 524 通过、契约 PASSED，已部署；按用户要求后续暂停 DLL 生成，等并行 agent 代码稳定后再统一重建。

## 0.36.1-reserve-bind - 2026-08-11

- 储备缚丝（SYS-TOOL-022）：`ReserveBindHudDriver` 接管 `tool.Reserve_Bind`，HUD 上限随有效工具等级（1/1、2/2、3/3）、初始=等级、坐椅回初始；`ReserveBindFreeBindPatch` 挂 `ToolItem.SavedData` setter 检测 `AmountLeft` 1→0，充能 >0 则 -1 并 `CollectFree(1)` 立即恢复；白槽击败敌人 +1（≤当前上限）；`ReserveBindTool.cs` 等级文案更新。
- 测试：`ReserveBindState`/`ReserveBindHudDriver` 用例 + `ToolEquipIconDriver` 跳过 Reserve Bind；`dotnet test` 全绿；构建 0 警告；契约 PASSED；已按 Skill 5.1 部署。游戏内行为待本机验证。

## 0.36.0-rage-normal - 2026-08-11

- 普通亡怒（第一阶段）猎手/收割者/漫步者/野兽实现：
  - 全局被动门控从 Ionia 切换为白色工具 亡者之怒（`Passives.PassiveToolName` 默认 `Fury of the Fallen`）；Ionia 保留骰子白显示等专属逻辑。
  - 猎手：新增 `HunterStateAccessor`，亡怒期间把原版专注强制到 12 层（`CurrentMeterHits = HunterCombo2Hits + HunterCombo2ExtraHits`），保留 Mod 连击下限 6；工具 +1 级仍归征服者。
  - 收割者：`ReaperStateAccessor` 增加写能力，`ReaperRageDriver` 亡怒期间强制 `IsInReaperMode=true` 并刷新 `ReaperModeDurationLeft`。
  - 漫步者：`WandererRageDamagePatch` 亡怒期间对玩家近战/针刺伤害（Nail/Generic/Heavy/SharpShadow）×`Rage.WandererDamageMultiplier`（1.75）。
  - 野兽：`BeastStateAccessor` 增加狂暴激活/锁血；`BeastRageDriver` 直接写 `warriorState` 激活原版狂暴、`RageModeHealCount` 锁血，按治疗/Bind 解锁；`BeastRageFlashSuppressPatch` 抑制左上角闪动（`BindOrbHudFrame.PlayFrameAnim`）。上限1双状态叠加/10秒属亡怒plus，不做。
  - 四个纹章注册对应 `IRageBehavior`（门控=亡者之怒+纹章+一格血）。
- 测试：`dotnet test` 511 通过 / 0 失败（新增门控行为、野兽锁血/解锁、收割者保持强化、漫步者倍率校验）；契约 PASSED；`tools/build.ps1` 构建部署。
- 文档：docs/03 HUN-020/021、REA-020、WAN-020、BEA-020、SYS-RAGE-007 与未决清单更新；docs/01、CHANGELOG、SKILL 门控文案、Ionia/亡者之怒描述同步；xlsx 第 2 页野兽普通亡怒移除“上限1双状态叠加”从句（输出对齐副本）。

## 0.35.0-marked-health-vanilla-blue-tint - 2026-08-11

- 红绿血改版：删除自定义 `MarkedHealthLedger`/`MarkedHealthPool`/`MarkedHealthNegotiator`/克隆面罩视觉，存储统一走原版 `PlayerData.healthBlue`，加蓝血统一调用 `GameManager.AddBlueHealthQueued()`（公开方法 E1，逐格入队，满 9 触发原版等离子化）。
- 溢出与被动授予：野兽（强化+生质液瓶）与女巫（Bind+生质液瓶）门控溢出、掠食者、不灭之握、迅捷步伐全部改为 `IGameApi.AddBlueHealth`；未命中门控的溢出不做自定义处理。
- 染色：新增 `BlueHealthTintBridge`，直接染真实蓝血面罩——装备野兽=红、女巫=绿、其他=原版蓝；`BlueHealth.MarkActive`/`CheckPoison` Postfix 即时处理新面罩与蓝转紫；紫血（`Is Poison=true`，花芯囊 Pimpilo + 等离子药瓶）跳过染色，保留原版爆炸。
- 配置：`Health` 只保留 `Enabled`/`LifebloodSyringeToolId`/`BeastEnhancementHealCap`/`BeastChargedAttackHealAtQuota`，移除红/绿/紫/蓝上限、溢出转蓝上限、吸收开关、换纹章/坐椅开关与面罩布局参数。
- 测试：`dotnet test` 全绿；契约校验 PASSED；`tools/build.ps1` 自动部署。

## 0.34.1-blue-tool-16-17 - 2026-08-11

- 蓝黄工具表 16/17 号（撬赃钩/伏特丝）等级 2/3 与白槽特殊功能接线：
  - 伏特丝：`Gameplay.ZapDamageMult` getter Postfix（等级2 +0.25、等级3 +0.50，白槽额外 +0.25）；电击 tick 与水面放电保持原版；
  - 撬赃钩：`ToolEffectSpec.ClawlineDamageMultiplier`（等级2=2、等级3=4）接入 `GetDamageMultiplier`（RepresentingTool 缩放回退，待本机验证）；白槽 Clawline 免丝按 `HeroController.cState.whipLashing` 反射判定 `TakeSilk` Prefix 跳过。
- `ToolEffectSpec` 新增 `ClawlineDamageMultiplier/ClawlineNoSilkCost`、`SilkSkillDamageBonus/SilkSkillDamageWhiteBonus` 并完成 Merge；两个工具文件登记 E/F/G 数据与文案。
- 状态说明：本批次代码在并行 MarkedHealth 重构开始前已编译通过（0 错误 0 警告）；当前树被并行删除重构打断，`dotnet test`/部署暂无法执行；`丝之歌纹章进化.xlsx` 的「纹章功能开发」页被并行重构移除，HUN-035 的 xlsx 更新暂缓。

## 0.34.0-rage-rules - 2026-08-11

- 亡怒规则按用户确认更新：
  - 手动 `上 + 治疗` 且当前血量为 1 → 血量上限投影为 1（新增 `IGameApi.SetTemporaryMaxHealth`，运行时直写 `PlayerData.maxHealth` 并缓存原值；退出超级亡怒/死亡/坐椅/换纹章/场景切换/Dispose 恢复，U：未走 Prepatcher，存档风险待验证）。
  - 超级亡怒自动检测只在血量上限变化时进行：`RageContext.MaxHealthChanged` + 状态机仅在变化帧评估 `CanEnterSuperRage`；通用规则改为 1 血 + 上限 1 格 + 无碎面甲 + 无蓝血（`RageRules.CanAutoSuperRage`）。
  - 受击不再清空超级亡怒叠层，只有时间归 0 才清空（`HunterRageBehavior.OnPlayerDamaged → Keep`；`Rage.ResetBonusOnDamage` 默认 false）。
  - 蓝黄工具 +1 级保持归征服者（HUN-002），亡怒不再提供工具等级奖励（文档明确）。
  - `Rage.Input.HealActionCandidates` 默认改为 `cast,quickcast`（E1：原版缚丝/治疗动作 = `HeroActions.Cast`）。
  - `hasFracturedMask` 改用 E1 数据源 `Gameplay.FracturedMaskTool.IsEquipped && SavedData.AmountLeft > 0`（替换旧 `ShardRepairCount` 近似）。
  - 修复 `_manualRequestConsumed` 在自动进入超级亡怒时被误置位、导致到期后手动无法再次进入的问题。
- 测试：`dotnet test` 530 通过 / 0 失败；契约 PASSED；`tools/build.ps1` 构建部署。
- 文档/表格：docs/03 HUN-021/022/024 与 SYS-RAGE-001/006/007 更新；docs/01、CHANGELOG 同步；`丝之歌纹章进化.xlsx` 第 2 页（纹章相关）用 `tools/align_crests_xlsx.py` 对齐（猎手亡怒plus 单元格），第 3 页（蓝黄工具）保留。主文件被 Excel 占用，对齐副本输出为 `丝之歌纹章进化.已对齐.xlsx`，关闭 Excel 后替换即可。

## 0.33.0-key-audit-decompile - 2026-08-11

- 反编译 Key 审计（ilspycmd 10.1.1，`Assembly-CSharp.dll` SHA-256 `70713BB2...7114BB`，MVID `d16b7df...`）：新增 `工具/反编译-2026-08-11_Key审计/`（InputHandler/ToolItemsData/ToolItemLiquidsData），并把确认结果登记到 `查证笔记.md`、`GAME_KEYS.md`、`game-key-registry.json`。
- 确认 `HeroActions.Dash`（memberId `...:04000C60:F`）与 `InputHandler.Instance.inputActions`（public 字段）；`DashStateAccessor` 由反射链改为直接 `InputHandler.Instance.inputActions.Dash.IsPressed`（E1）。
- 确认 `ToolItemStatesLiquid.RefillRefills(false)` 为液体系工具补满入口；`ArchitectToolRepairPatch` 对 Flea Brew/生质液瓶等液体系工具额外补满 refills（原实现只写 `AmountLeft`，不完整）。
- 确认 `HealthManager.lastHitInstance`（E1）用于法术击杀判定；蓄力斩冲刺阶段无敌仍无 vanilla 成员（保持对象名近似，U）；Flea Brew Buff 触发链仍 U（复用 WIT-016 探针）。
- 审计中发现并修复 Rage 外部 WIP 问题：`RageStateMachine.HandlePlayerDamaged` 不再提前覆盖 `_lastContext`，使“血量上限变为 1 时自动进超级亡怒”恢复生效。
- 验证：`dotnet test` 530 通过 / 0 失败；契约校验 PASSED（4 个既有警告）；`tools/build.ps1` 构建部署成功；游戏内验证待进行。

## 0.32.1-blue-tool-18-19 - 2026-08-11

- 蓝黄工具表 18/19 号（速射索/纯净花环）等级 2/3 与白槽特殊功能接线：
  - 速射索：`HeroController.ThrowTool(bool)` Prefix/Postfix 用 `queuedAutoThrowTool` 计数实现“手动 1 次 + 自动 N 次”（等级2=3、等级3=4，每次照常消耗弹药）；白槽把多投掷链扩展到 Flintstone/Flea Brew/Lifeblood Syringe 三个工具；
  - 纯净花环：等级3 `AddToMaggotCharmTimer`/`DidMaggotCharmHit` Prefix 完全免疫（`MaggotCharmHits` 不再增加）；等级2 订阅 `HealResolved` 调用私有 `ResetMaggotCharm()` 修复；白槽订阅 `EnemyKilled` 修复。
- `ToolEffectSpec` 新增 `QuickSlingThrowCount/QuickSlingWhiteSlotModifier`、`MaggotImmune/MaggotRepairOnHeal/MaggotRepairOnKill` 并完成 Merge；两个工具文件登记 E/F/G 数据与文案。
- `丝之歌纹章进化.已同步.xlsx` 更新：WIT-032（净界花环）标记“已接线”；三个 sheet 与格式保留。
- 本机验证：`dotnet test` 524 通过 / 0 失败；契约 PASSED；`tools/build.ps1` 0 错误 0 警告并部署。速射索白槽修饰工具是否实际生效待游戏内确认。

## 0.32.0-shaman-phase-rush - 2026-08-11

- 奥术彗星（SHA-001）确认已实现，仅更新文档。
- 新增相位猛冲（SHA-016）：`shaman.phase` 蓝 8/8 倒计时（贴图 17.png）——法术造成击杀后获得 8 秒跳蚤蜜酿并把图标置为 8/8，每秒 -1 层；再次法术击杀刷新；门控关闭/死亡清零，坐椅/场景保持倒计时。
- 法术击杀判定：`GameEventHub.SpellKilled` + `GameEventPatches.SendDeathEventPostfix` 读取 `HealthManager.lastHitInstance`（E1 私有字段反射缓存），`IsHeroDamage && AttackType == Spell` 时发布。
- `FleaBrewApplicator` 支持自定义时长（默认 3s，萨满用 8s 实例）；`StatusIconTimer` 新增 `ResetToZero()`。
- 验证：`dotnet test` 524 通过 / 0 失败；契约校验 PASSED（4 个既有警告）；`tools/build.ps1` 构建部署成功（含 17.png）；游戏内验证待进行。

## 0.31.2-infinite-stack-and-fractured-mask - 2026-08-11

- 无限叠伤（`SYS-TOOL-020`）：`infinite.stack` 白 10/10 图标，亡者之怒佩戴且血量上限 1 时生效；每 6 次普通针刺命中 +5（可叠至 999），任意造成伤害或缚丝刷新 10 秒倒计时，归零清零；中心显示当前普通针刺伤害（`PlayerData.nailDamage` + 加成）；`HealthManager.Hit` Prefix 对 `AttackTypes.Nail` 追加平坦伤害。
- 碎面甲 6/6（`SYS-TOOL-021`）：`tool.Fractured_Mask` 红 6/6，初始充能=有效工具等级（1/2/3），坐椅恢复初始；`PlayerData.TakeHealth` Prefix/Postfix 检测破碎，充能 >0 则 -1 并恢复 `AmountLeft`；白槽击败敌人 +1（上限 6）。
- 基础设施：`StatusIconLedger.SetText` + `StatusIconState.CenterText` + HUD 宿主中心数字文本（`LegacyRuntime.ttf` 兜底 `Arial.ttf`）；新配置节 `InfiniteStack` / `FracturedMask`；静态桥 `InfiniteStackBridge` / `FracturedMaskBridge`。
- 测试：两个状态 + 两个驱动 + 账本 SetText + 工具驱动跳过碎面甲 + RegisterAllIcons；`dotnet test` 514 通过 / 0 失败；构建 0 警告；契约 PASSED；已按 Skill 5.1 部署。游戏内行为待本机验证。

## 0.31.1-blue-tool-20-24 - 2026-08-11

- 蓝黄工具表 20–24 号（长爪/灵火提灯/蚤母卵/针徽/罗盘）等级 2/3 与白槽特殊功能接线：
  - 长爪：`NailAttackBase.OnSlashStarting` Prefix/Postfix 按绝对倍率替换（等级2 长1.40/宽1.15，等级3 长1.60/宽1.225），女巫纹章额外加成，白槽长度 ×1.20；
  - 灵火提灯：`HeroWispLantern.OnEquipsChanged` Postfix 改写 `wispSpawnCooldown`（2s/1s，缓存原值可恢复），白槽 `TakeSilk(Wisp)` Prefix 免丝；
  - 蚤母卵：`PlayerData.SilkSkillCost` Postfix（等级2/3 = 2/1 缕，白槽移除满血门控）；
  - 针徽：`CurrentNailChargeTime/CurrentNailChargeBeginTime` Postfix（0.4/0.2 × 基础时间），白槽蓄力回丝 ×3（`SilkGain` + `AddSilk` pending 倍数）；
  - 罗盘：`Gameplay.WandererCritMultiplier` Postfix（当前值 +1/+2），白槽蓝↔黄互串（扩展 `WhiteSlotToolFilterPatch`）。
- `ToolEffectSpec` 新增 12 个字段并完成 Merge；5 个工具文件登记 E/F/G 数据与文案。
- `丝之歌纹章进化.已同步.xlsx` 更新：SHA-031（蚤母卵）/ SHA-032（灵火提灯）标记“已接线”；三个 sheet 与格式保留。
- 本机验证：工具相关测试 54 通过 / 0 失败；契约 PASSED；`tools/build.ps1` 0 错误 0 警告并部署。全量测试被并行开发遗留的 `ReaperChargeDriverTests` 缺失类型阻塞（与本任务无关）；顺带修复并行 `ArchitectToolRepairPatch` 的 struct==null 编译错误。

## 0.31.0-architect-electrocute-repair - 2026-08-11

- 电刑从收割者迁移至建筑师（ARC-051）：新增 `ArchitectElectrocuteDriver`（图标 `architect.charge` 红 3/3，贴图 2.png）——每 15 秒基础 +1 层，任意非追加玩家伤害每次 +1 层，满 3 层后下一次非追加伤害命中触发玩家周围燃爆（基础伤害 ×3、半径 3m）并清空；`Architect.Electrocute` 配置节可调；收割者移除电刑（REA-001 已取消）。
- 工具修复（ARC-002）：新增 `ArchitectToolRepairPatch`（`ToolItemManager.TryReplenishTools` Postfix）——建筑师纹章 + Ionia 门控下，任意补弹入口触发时把其他纹章已装备工具修复到满（不扣费，U；半价费用链待探针）。
- 先攻（ARC-001）确认已实现，仅更新文档。
- 验证：`dotnet test` 486 通过 / 0 失败；契约校验 PASSED（4 个既有警告）；`tools/build.ps1` 构建部署成功；游戏内验证待进行。

## 0.30.0-beast-passives - 2026-08-11

- 黑暗收割（BEA-001/002）核对确认：强化期击杀 +4s（上限 10s）、下劈阶段无敌、强化期受伤不打断/不扣时均保留，仅更新文档。
- 掠食者（BEA-043）：满层蓄力攻击命中由“回白面具/条件转红血”改为直接 `MarkedHealthService.GrantRed(1)`（红血上限 9，不依赖生质液瓶/强化门控）；伤害 ×1.2 与命中清空层数保持不变。
- 蓄力斩冲刺阶段无敌：新增 `BeastPredatorChargeSlashInvulnPatch`（`NailAttackBase.OnSlashStarting` Postfix，对象名含 `Charge Slash` 时经 `BeastPassiveBridge.AcquireChargeSlashInvulnerability` 获取约 0.35s 无敌租约，U 近似）；移除原命中时 0.35s 租约。
- 验证：`dotnet test` 482 通过 / 0 失败（新增 GrantRed 3 例）；契约校验 PASSED（4 个既有警告）；`tools/build.ps1` 构建部署成功；游戏内验证待进行。

## 0.29.1-hud-master-switch-and-registration - 2026-08-11

- `UI.StatusIcons.Enabled` 总开关真正生效：关闭后整个 HUD 图标系统与被动玩法一起回原版（不创建图标宿主/工具刷新桥/图标 tick，不启动 rage 与被动驱动，不创建 rage 输入）；快捷切换、标记血、工具等级等非被动子系统不受影响。配置描述同步更新。
- 图标注册收敛为完整单一入口：新增 `StatusIconFeature.RegisterAllIcons`（装配前、`PassiveEffects` 构造前调用；passives 关闭时只注册亡怒与工具图标）与 `StatusIconLedger.RegisterRange`；删除 `PassiveEffects.RegisterIcons`；`StatusIconTimer` 不再自注册，未注册时由账本抛错。
- 测试：`RegisterRange`（批量/幂等/冲突）、`StatusIconFeature.ShouldStart/RegisterAllIcons`（总开关与注册门控）、`StatusIconTimer`/`CrestCycleDriver` 测试补预注册；`dotnet test` 479 通过 / 0 失败。
- 文档与 Skill：docs/03 新增 SYS-UI-006；docs/01、CHANGELOG、SKILL.md（架构地图/7.5 UI/测试矩阵）同步。游戏内行为待本机验证。

## 0.29.0-witch-passives - 2026-08-11

- 不灭之握重做（WIT-001）：`witch.cycle` 绿 4/4——普攻命中 +1 层、每 3 秒 -1 层、普攻刷新衰减 CD；层数 >0 时下劈伤害 ×1.5（Source 名启发式，U）；满 4 层充能下一次普攻，仅伤害 ×1.3，命中后 +1 绿血并清层；仅换纹章、卸载 Ionia、死亡清零。
- 新增迅捷步伐（WIT-016）：`witch.swift` 黄 10/10，贴图 10.png（Fleet Footwork）——每次冲刺 +1 层；层数 >0 且为偶数时该次冲刺获得无敌（约 0.35s）；长按冲刺跑每 0.8 秒 +1 层（`cState.isSprinting/dashing` + Dash 按住，E1）；满 10 层后下一次任意攻击命中 +1 绿血 + 3 秒跳蚤蜜酿并清层。
- 余震（WIT-002/006/015）暂移出女巫：`WitchAftershockDriver`/`WitchAftershockDamagePatch` 代码与测试保留待分配给其他纹章；`witch.aftershock` 不再注册 HUD 图标；缚丝链（WIT-003/004）保留。
- 跳蚤蜜酿：新增 `FleaBrewApplicator`（GameInterop），优先尝试定位原版 Flea Brew（U），未确认调用链前回退模组内 3 秒 `BuffState(Meade)` 并写日志；探针请求见 `artifacts/probes/WIT-016/request.md`。
- 新增 `DashStarted` 事件与 `DashSignalPatch`（`HeroController.Dash()` Postfix）；`DashStateAccessor` 反射缓存读取冲刺状态/输入。
- 验证：`dotnet test` 472 通过 / 0 失败；契约校验 PASSED（4 个既有警告）；`tools/build.ps1` 构建部署成功（含 10.png）；游戏内验证待进行。

## 0.28.2-decompile-rage-keys - 2026-08-11

- 用 MCP 反编译查证亡怒/输入/碎面甲/临时血量上限 Key（DecompilerServer 1.3.7.0，`Assembly-CSharp.dll` MVID `d16b7df8836a4f5694711c32983a4eee`）：
  - 输入：`InputHandler.inputActions` 类型 = `HeroActions`（Up/Down/Left/Right/MoveVector/Cast/QuickCast）；治疗/缚丝键 = `HeroActions.Cast`（`HeroActionButton.CAST` 映射，`ListenForCast` FSM 消费，静态 E1）。
  - 狂暴：`HeroController.WarriorState`（`WarriorCrestStateInfo`）字段全集；`RageHealTimeLeft` = 狂暴整体窗口（Duration+Grace，到 0 重置整状态），**非回血配额**；回血配额 = `GetRageModeHealCap()`（3/4）+ `RageModeHealCount`；`Gameplay.WarriorDamageMultiplier` + `HitInstance.RageHit` 伤害链；`WarriorRageDuration/GraceTime/HitAddTimePerHit/DamagedRemoveTime` 与 `HeroControllerConfigWarrior.rage*` 攻速。
  - 碎面甲：`Gameplay.FracturedMaskTool`（ToolItem）+ `ToolItem.IsEquipped` + `ToolItemsData.Data.AmountLeft`（`PlayerData.TakeHealth` 置 0 损坏）。
  - 血量：`PlayerData.maxHealth/maxHealthBase/CurrentMaxHealth/healthBlue`、`BlueHealth.ActiveCount`、`AddToMaxHealth/MaxHealth/MaxHealthKeepBlue/AddHealth`。
  - 猎手：`Gameplay.HunterComboHits/HunterComboDamageMult/HunterCombo2*` 数值字段属性。
- 落库：`工具/反编译-2026-08-11_亡怒输入与状态MCP/`（README/源码摘录/`mcp-evidence.json`）、`查证笔记.md` 第 7 节；`GAME_KEYS.md` 第 14 节、`game-key-registry.json`（+14 条 E1，移除 `beast.enhancement.heal-time-left` 未决）、`config/game-bindings.json`（+10 个 `required:false` 候选）同步；docs/03 未决问题 19 已解决、新增 23。
- 未验证：Bind FSM 运行触发（Cast vs QuickCast）仍需游戏内探针；本任务只做证据与登记，未改玩法代码；契约校验 PASSED（4 个既有警告）。尝试 `tools/build.ps1` 部署运行配置失败：当前工作区存在 0.28.1 蓝色工具效果相关未完成代码（DashStateAccessor/FleaBrewApplicator/WitchPassiveBridge/PassiveEffects 签名），与本任务无关，待其修复后再部署。

## 0.28.1-blue-tool-effects - 2026-08-11

- 蓝黄工具表前 5 个蓝工具（Mosscreep Tool 1/2、Lava Charm、Bell Bind、Poison Pouch）等级 2/3 与白槽特殊功能接线：
  - `ToolEffectSpec` + `ToolDefinition.ResolveEffects(level, inWhiteSlot)`：每个工具文件登记 `Level2Effects/Level3Effects/WhiteSlotEffects`；
  - `BlueToolEffectPatches`：德鲁伊绿丝球数量（2/4、4/8）与白槽直接产丝；熔岩钟等级3火免/等级2冷却1秒/白槽寒冷免疫；护佑钟白槽治疗不可打断 + 护盾伤害×2/×3；花芯囊中毒伤害×2/×3 + 白槽叠加中毒时间；
  - `WhiteToolSystem.IsEquippedInWhiteSlot`：白槽特殊功能唯一门控。
- 新增反编译：`DamageTag`、`TagDamageTaker`、`TagDamager`、`DamageTagInfo`、`SilkSpool`（`工具/反编译-2026-08-11_工具升级系统/`）。
- `丝之歌纹章进化.xlsx` 第一页同步：16 个“待实现”行按蓝黄工具表（第3页）修正描述；HUN-036/039 标记“已接线”；原文件被 Excel 占用，更新版另存为 `丝之歌纹章进化.已同步.xlsx`。
- 本机验证：本次相关测试 37 通过 / 0 失败；主工程构建 0 错误 0 警告并部署；契约 PASSED。全量测试中 `HunterToolLevelProjectionTests.Rage_KeepsMinStacksAndCharmProjection` 为并行开发中失败项（与本任务无关）。

## 0.28.0-conqueror-lethal-tempo - 2026-08-11

- 征服者规则修正（HUN-002/004）：每次普攻（`AttackKind.Normal` 非追加）命中 +1 层；每 5 秒无普攻伤害 -1、之后每 5 秒 -1，普攻刷新衰减 CD；移除受击 -2、12 层回 1 血、6/12 层护符投影；满 12 层改为“全部蓝黄工具临时 +1 级”（`HunterToolLevelProjection` + `ToolLevelService` 来源偏移 `hunter-conqueror`，可与国王之魂/编织者之歌叠加）。
- 致命节奏规则修正（WAN-001/003）：`enemy.damage.Spell` 标签伤害不计层，十字绣（Skill + Spell 代理）仍计层；每层攻速 +6%、满 6 层距离 +25%、每 6 秒无伤害 -1 层保持不变。
- 生命周期统一：两个被动仅换纹章、卸载 Ionia、死亡清零；治疗、坐椅、场景切换不再清零；`Wanderer.ResetOnHeal` 默认改为 `false`。
- `ToolLevelService` 重构为多来源叠加偏移（`SetOffset(source, offset)` / `ClearOffset(source)`），`WhiteCharmLevelDriver` 改用 `white-charm` 来源。
- 验证：`dotnet test` 458 通过 / 0 失败；契约校验 PASSED（4 个既有警告）；`tools/build.ps1` 构建部署成功；游戏内验证待进行。

## 0.27.1-strong-refresh-window - 2026-08-11

- 收割者强攻（REA-060）：强化开始后的“前 4 秒丝球掉率窗口”由“仅进入强化时开启”改为“强化期间再次缚丝完成时刷新并重置窗口”（`ReaperStrongAttackDriver.OnBindCompleted`）。
- 新增测试：`BindCompleted_WhileEnhanced_ResetsDropRateWindow`、`BindCompleted_NotEnhanced_DoesNothing`。
- 验证：`dotnet test` 448 通过 / 0 失败；契约校验 PASSED（4 个既有警告）；`tools/build.ps1` 构建部署成功；游戏内验证待进行。

## 0.27.0-fireblade-rework - 2026-08-11

- 新增“火刀”被动（`FIRE-001`）：燧石板第二形态，**不作为工具、不出现在工具栏**，仅 HUD 图标 `reaper.fireblade`（红，3/3，贴图 `game:tool:Flintslate`）；承接原丛刃全部效果——挥刀窗口叠层（0.20–0.30s +1、0.27–0.30s +3）、层数 >0 普攻按攻击开始快照 ×(1+2×火刀Buff加成)、3 层拼刀/冲刺/蓄力燃爆、普攻耗 1 层、火刀视觉；门控 = 收割者纹章 + Ionia。
- 丛刃（`reaper.subblade`，红 3/3）效果重做：每 10 秒获得 3/3 充能，充能期攻速 +30%（`ReaperSubBladeAttackSpeedPatch`），每次普攻消耗 1 层，3 次后清空并重新计时；换纹章/卸载 Ionia/死亡清空，坐椅/场景不清零。
- 强攻（`reaper.strong`）改为 16/16：强化开始后的前 4 秒丝球掉率 15%/50%/35%，4 秒后恢复原版；强化期间丝球自然消失/缚丝完成自动收集；蓄力斩碰撞箱放大为 1.6（原版 1.3）。移除旧“充能 3 次普攻 + 攻速 20%”机制。
- 配置：`Reaper.StrongAttack` 新增 `DropRateWindowSeconds`（默认 4.0）；`Reaper.SubBlade` 改为 `CycleSeconds/AttackSpeedBonus/ChargedAttackCount`；原窗口/燃爆数值迁至 `Reaper.FireBlade` 配置节。
- 验证：`dotnet test` 446 通过 / 0 失败；契约校验 PASSED（4 个既有警告）；`tools/build.ps1` 构建部署成功；游戏内验证待进行。

## 0.26.0-passive-gate-architecture - 2026-08-11

- 架构重构：功能不再按纹章实现，改为“被动效果提供功能、纹章做门控”。
  - 新增 `PassiveGate`（纹章 ID + Ionia 工具门控 + 开关）与 `PassiveCrestIds`（被动 → 门控纹章单一来源）；`IPassiveEffect` 增加 `Gate`/`Icons`。
  - 7 个纹章被动 + 丝母统一由 `PassiveEffects` 在换纹章/工具变化/场景变化时刷新门控；驱动内不再硬编码纹章 ID 判断。
  - 猎手护符投影迁入 `HunterCharmProjection`（原 HunterCrestModule 逻辑）；丝母迁入 `SilkMotherPassive`；删除 `ICrestModule`/`CrestModuleRegistry`/`CrestModuleFactory`/`Features/Crests` 模块层。
  - `FeatureRuntime` 仅保留共享状态 UI 投影；`CrestPassiveIconDriver` 的纹章→图标映射改由被动登记生成（`PassiveEffects.BuildCrestIconTargets`），删除硬编码 `StatusIconDefaults.CrestIconKeys`。
  - 行为等价；此前无门控的 WitchGrasp/Architect/Shaman/BeastEnhancement 计时被动现在按各自纹章门控（预期修正）。
  - 验证：`dotnet test` 440 通过 / 0 失败；契约校验 PASSED（4 个既有警告）；`tools/build.ps1` 构建部署成功；游戏内验证待进行。

## 0.25.3-overflow-blue - 2026-08-11

- SYS-HEALTH-011 溢出转蓝血：全部未命中红/绿门控的溢出治疗进蓝血池，上限 `Health.OverflowBlueCap`（默认 27，原版蓝血 9 的 3 倍）；野兽（强化+生质液瓶）与女巫（缚丝 Bind+生质液瓶）门控不变，命中时溢出进独立红/绿池（各 9），不占蓝池，红/绿满则丢弃、不 spill。
- 蓝池容量保持 `BlueMarkedCap=99`（WIT-025 预留）；换纹章红/绿/紫→蓝不受 27 限制；坐椅/死亡清空、切场景保留、吸收顺序蓝→红→绿→紫均不变。
- 视觉：`MarkedHealthVisualHost` 新增蓝池渲染（原版蓝血贴图不染色），单行排布、按 HUD 相机宽度自动换行（`BlueRowMaxPerRow=0` 自动、失败回退 11，`BlueRowMargin=1.0`），第二行 Y 偏移 `BlueSecondRowOffsetY=-2.4`；新增纯逻辑 `MarkedMaskRowLayout`。
- 配置：`Health.OverflowBlueCap/BlueRowMaxPerRow/BlueRowMargin/BlueSecondRowOffsetY` 加入 F1 配置与 `balance.example.json`；测试新增溢出 27 封顶、门控不占蓝、红蓝/绿蓝共存、换纹章转蓝不限 27、行布局等用例。

## 0.25.2-rage-system - 2026-08-11

- 共享亡怒系统补完（SYS-RAGE-001~007，横向系统；首个消费者=猎手 HUN-020~025）：
  - Core：`RageStateMachine` 增加超级亡怒计时、攻击叠层计数（每 N 次命中 Bonus+1）、治疗请求处理（刷新/退出/放行）、受伤处理（保留/清零/退出）、生命周期策略 `ShouldResetOn`；新增 `RageBehaviorRegistry`（支持 Hunter_v2/v3 前缀匹配）与 `Rage` 配置节；`DecayingStackCounter` 增加 Floor 支持（亡怒最低层数）。
  - Feature：`RageFeature` 成为亡怒唯一所有者（订阅纹章切换/受伤/治疗/命中/坐椅/死亡/场景，驱动状态机并发布 `RageSnapshot`）；`HunterRageBehavior` 实现 HUN-020~025 策略；`RageStatusDriver` 改为消费 `RageFeature`；`HunterCrestModule` 亡怒时强制最低 6 层 + 护符 2 级投影，退出后按真实层数恢复；`FeatureRuntime` 投影接入亡怒状态与剩余时间。
  - GameInterop：`GameEventHub.HealInterceptor` + `AddHealthPrefix` 返回 false 实现“超级亡怒治疗键被消费”；`RageInputSource` 读取游戏 inputActions 的 up+heal（候选配置化，U 待探针，找不到自动禁用，不回退固定键）；`HunterRageDamagePatch` 在 `HealthManager.Hit` 前缀给近战命中加 `BonusCount × 5` 固定伤害。
  - 配置：新增 `Rage`（共享默认值）与 `Rage.Input`（手动超级亡怒动作候选）；`balance.example.json` 同步。
  - 未验证/待确认：`HasFracturedMask` 暂用 `MarkedHealth.ShardRepairCount>0` 近似（U）；手动进入超级亡怒尚未实现“血量上限变 1”（U，缺临时上限投影绑定）；HUN-024“中断清零”当前实现=受击清空叠加、不退出超级亡怒（待用户确认）；`Rage.Input` 治疗动作名默认 bind/heal/focus（U）。
  - 本机验证：`dotnet test` 422 通过 / 0 失败；契约校验 PASSED（4 个既有警告）；`dotnet build` 0 错误 0 警告；已按 Skill 5.1 约定构建并部署。

## 0.25.0-docs-xlsx-sync - 2026-08-11

- 对照 `丝之歌纹章进化.xlsx` 做全量状态审计：
  - docs/03 更新 HUN-001~004/020、BEA-001/002/014、WIT-001/002/014、MOT-001/002/004/006 等状态为“已实现/部分实现（待本机验证）”，并在 HUN-030/ARC-034/MOT-002 备注标明死代码/未接线事实；SYS-UI-004/SYS-TOOL-013 历史条目改为可识别状态前缀。
  - `tools/gen_crests_xlsx.py`：状态词新增“已接线/待确认”；新增 `--merge` 模式（只更新“纹章功能开发”表，保留 Sheet1/蓝黄工具）；`WIDTHS` 提为模块常量。
  - 重新生成后 245 行、3 个 sheet 全保留，状态分布：已实现 29 / 已接线 3 / 部分实现 13 / 开发中 20 / 待实现 153 / 规划 24 / 备选需求 1 / 待用户确认 1 / 待确认 1。
  - 原 xlsx 被 Excel 锁定，对齐版输出为 `丝之歌纹章进化.已对齐.xlsx`，关闭 Excel 后替换即可。
- 删除清单（待批准执行）：`Core/Charms`（除规划脚手架外）、`Core/Combat/DamagePipeline/CritChanceModifier`、`Core/Resources/*`、`TimedStackCounter`、`CrestRuntimeState`、`BuffState`、`PityCritCounter`、`HealthConversionService`、`InputChordRouter`、`CrestCycleDriver`、`BossFsmAccess`、`UiProjection` 投影链、`IGameApi` 未用方法等，详见会话结论。

## 0.25.1-blue-yellow-tool-files - 2026-08-11

- 蓝/黄工具逐文件化：每个蓝工具一个定义文件（`Features/Tools/Blue/`，23 个）、每个黄工具一个定义文件（`Features/Tools/Yellow/`，13 个）；`BlueTools.All` / `YellowTools.All` 改为引用各文件 `ToolDefinition`，HUD 图标目录与 3 级上限不变。
- `ToolDefinition` 增加 `Level1Effect` 登记位；每个工具文件内对应等级 1（原版，未修饰）/等级 2（待实现）/等级 3（待实现），后续功能按文件填充。
- 新增 `ToolDefinitionTests` 契约测试（蓝 23 / 黄 13、三档等级槽、名称唯一、蓝黄 HUD Max=3、骰子除外）。
- 本机验证：`dotnet test` 403 通过 / 0 失败；契约校验 PASSED（4 个既有警告）；`tools/build.ps1` 构建 0 错误 0 警告并已部署。

## 0.24.16-beast-rage-bind-fsm - 2026-08-11

- BEA-005：野兽强化状态再次治疗无强化动作前摇，且不触发爪镜。
  - 静态 FSM 导出（heroloading_assets_all.bundle `Hero_Hornet | Bind`，E1）：`Take Control --[WARRIOR]--> Warrior Kickup`，`Binding --[FOCUS COMPLETED]--> Dazzle?`。
  - 新增 `GameInterop/Patches/BeastRageBindFsmPatch.cs`：`PlayMakerFSM.Start` Postfix 在 `Warrior Kickup` 首位插入旁路（强化中直接发 `FINISHED` 跳到 `Warrior`），并在 `Dazzle?` 首位把 `Is Dazzle Equipped` 临时置 false（下一次完整 Bind 由 `Set Bind Anims` 重新计算，不永久关闭爪镜）。
  - 接线：ModBootstrap 自动 Patch/Unpatch；找不到 `PlayMakerFSM.Start` 或 FSM 状态缺失时仅日志并禁用，不阻断启动。
  - 待本机验证：强化中按治疗键是否无跃起前摇、无爪镜闪光，且强化状态刷新/耗丝行为不变。

## 0.24.15-lifeblood-hud-fsm-audit - 2026-08-11

- 调研（无代码变更）：静态导出原版生命血 HUD 全部 FSM，E1 证据落库。
  - `coremanagers_assets__gamecameras.bundle`：`Health 1/2+ → health_display`（面罩格，仅 Health Number 不同）、`Health → Blue Health Control`（蓝血生成/吸收/上限/溢出特效总控）、`Hive Health Regen`、`Init HP On Iv Open`、`Low Health FX`、`Cap R → Shatter`、`Fractured Mask → Animation`。
  - `localpoolprefabs_assets_shared.bundle`：`Blue Health → blue_health_display`（Appear/Idle/Break/Destroy，动画 Blue Appear/Blue Idle/Blue Break/Blue Break Fast）、`Blue Health → Jitter Control`。
  - 关键常数/行为：原版蓝血上限 `Constants.MAX_BLUE_HEALTH = 9`；蓝血 spawn 布局 `x = -10.32 + 0.94 × (maxHealth + BlueHealth.ActiveCount)`、`y = 7.69`；蓝血面罩缩放 0.75、z=-2；`Blue Health Control.Do Heal?` 会先 `AddHealth(1)` 再显示蓝血。
  - 导出工具（复用 FSMExpress 解析库，只读）与全部 FSM 文本：`artifacts/probes/HEALTH-001/fsm-dump/`；反编译新增 `工具/反编译-2026-08-11_生命血HUD与FSM/`。
  - `查证笔记.md` 新增 1.28 节；`docs/03` SYS-HEALTH-001/009 状态更新。

## 0.24.14-beast-witch-bind - 2026-08-11

- 野兽：溢出转红血需“强化状态 + 满格 + 生质液瓶”（`MarkedHealthService` 增加 `BeastEnhancementActive` 门控），红血上限 9。
- 女巫余震：上限 9 → 10；层数 >0 时下劈/冲刺 ×1.5，且冲刺进入无敌（`HeroController.Dash` Postfix + 0.35s 无敌租约）。
- 女巫缚丝链（`WitchBindDriver`）：缚丝命中 → 链激活约 3 秒，链内耗丝 ≥9 降为 5（`HeroController.TakeSilk` Prefix）；缚丝完成但窗口内无治疗 → 返还 5 格丝线（[待实测]）。

## 0.24.13-tool-upgrade-wiring - 2026-08-11

- 信息获取优先级写入 Skill（仓库版 + 已安装版）：① 优先检索 `工具/` 本地 mod 代码（E3 参考）；② 找不到再反编译本机游戏源文件并记录（E1）；③ 探针只作最后兜底。未检索 `工具/` 前禁止先写探针请求或断言“缺少 API”。
- 工具升级系统（SYS-TOOL-001/003/011）按新流程接线，不依赖探针：
  - 工具伤害：`HitInstance.RepresentingTool`（E1 反编译）识别工具命中，`HealthManager.Hit` Prefix 叠加伤害倍率；
  - 弹药容量：`ToolItemManager.GetToolStorageAmount` Postfix；
  - 补弹费用：`ToolItem.ReplenishUsageMultiplier` Postfix（与 ReplenishTools 挂点一致，E3 行为参考）；
  - 冷却：`ToolItemBasic/LerpStates/States/ToggleState.Usage.ThrowCooldown` getter Postfix（ToolItemSkill 继承 Basic、ToolItemStatesLiquid 继承 States）；
  - 工具使用事件：`ToolItemManager.ReportBoundAttackToolUsed(AttackToolBinding)` Postfix → `GameEventHub.ToolUsed`。
  - 新补丁文件 `GameInterop/Patches/ToolUpgradePatches.cs`，全部薄补丁，规则仍在 `ToolUpgradeService`；等级为 0 时恒等、不影响原版。
- 反编译落库：`工具/反编译-2026-08-11_工具升级系统/`（HitInstance/DamageEnemies/HealthManager/ToolItem 子类/AttackTypes，SHA-256 `70713BB2...7114BB`）；`查证笔记.md` 新增 1.26 节；`config/game-bindings.json` 新增 `tool.use.resolved` / `tool.capacity.get`；`GAME_KEYS.md` 13.1 与 game-key-registry 同步 E1 符号。
- `docs/03_功能整合.md`：SYS-TOOL-001/003/011 更新为“部分实现（已接线，待本机验证）”；SYS-TOOL-010 改为签名 E1 + 全量 ID 清单 E3；SYS-TOOL-012 等级来源仍待用户确认。
- 本机验证：`dotnet test` 393 通过 / 0 失败；契约校验 PASSED（4 个既有警告）；`tools/build.ps1` 构建 0 错误 0 警告并已部署到 `BepInEx\plugins\CrestsEvolve`。

## 0.24.12-wanderer-passive-complete - 2026-08-11

- 漫步者被动收尾：叠层改为“每段玩家伤害 +1”（不再排除法术/技能），蓄力攻击 5 段、十字绣 4 段分别叠 5/4 层；满 6 层距离 +25%、受击不打断、6s 无伤害 -1 层、拼刀后第一刀必暴（连续拼刀不叠加）沿用既有实现。
- 原版暴击强化/竖琴：`WandererLuckyPatch` 使层数 >0 时 `IsWandererLucky=true`（即使丝线 <9），层数归 0 后回落到原版 silk>=9 判定（已核对原版 getter 反编译）。
- 测试新增：技能伤害计层、蓄力 5 段、十字绣 4 段。

## 0.24.11-white-text-timer-reaper-scale - 2026-08-11

- 白工具名称/描述修正：按 Needleforge `AddTool` 的 `LocalisedString(Key, Sheet)` 语义补齐全部白工具文案（Ionia/亡者之怒/虚空之心/蜂巢之血/国王之魂/编织者之歌），`WhiteToolTextPatch` 对 `Language.Get` 兜底 + `languages/zh.json`/`en.json` 补齐，不再显示错误键名。
- 计时清零规则：野兽掠食者、女巫不灭之握、建筑师先攻、萨满奥术彗星、收割者电刑的计时不再因坐椅子/切场景清零，只在死亡与各自触发条件（攻击/技能/满层清空）时清零。
- 收割者强化蓄力攻击变大：`ReaperChargeSlashScalePatch` 参考 BetterReaper `GREAT_SLASH_SCALE`（原版 1.3 → 强化 1.45，相对 29/26），仅强化模式放大、退出恢复。
- 生命血模板找不到的警告降级：首次 Warning，之后切场景/标记血变化时只打 Debug，减少噪音。

## 0.24.10-log-diagnosis-fixes - 2026-08-11

- 日志排障（读 LogOutput.log 后修复）：
  - `HudStatusIconHost` 的行重排完整子物体日志只打印一次（原来每次装备变化都整行刷屏）；
  - `LogStatusIconPresenter` 完整快照默认关闭，由 `Debug.TraceEvents=true` 开启（原来每秒刷屏）；
  - `MarkedHealthVisualHost` 增加 `Resources.FindObjectsOfTypeAll<BlueHealth>` 兜底定位（HUD 树找不到时也能找到未激活的生命血遮罩），并在每次标记血变化时补安装尝试——修复“红/绿生命血模板 resolved=0”问题。

## 0.24.9-architect-shaman-ionia-desc - 2026-08-11

- 建筑师先攻（`architect.cycle`，蓝 10/10）：10s 正计时，满层后下一次攻击命中获得与伤害等额的碎片（`IGameApi.AddShards` → `PlayerData.AddShards`，E1）。
- 萨满奥术彗星（`shaman.cycle`，蓝 10/10）：10s 正计时，满层后下一次技能伤害命中在玩家位置召唤蓝色灵火（反编译确认原版 `HeroWispLantern.wispPrefab`，E1；兜底 `Effects.LifebloodHealEffect`）。
- Ionia 工具描述：写入全部已实现被动（征服者/致命节奏/电刑/强攻/从刃/掠食者/黑暗收割/不灭之握/余震/先攻/奥术彗星/国王之魂/编织者之歌）；新增 `languages/zh.json`+`en.json`（I18N 可选）与 `Language.Get` Prefix 运行时兜底，不依赖 I18N 也能显示。

## 0.24.8-marked-health-visuals - 2026-08-11

- 生命血视觉宿主实装（SYS-HEALTH-001）：运行时定位原版生命血（蓝血）面罩模板并克隆，染成红色（野兽红血）/绿色（女巫绿血），保留原对象 FSM/tk2d 贴图动画。
- 模板定位：优先 `Health.MaskRowAnchor` + `MaskTemplateObjectName`；否则动态搜索 HUD 下带 `BlueHealth` 标记组件的对象（E1 反编译确认：每个生命血面罩都带 BlueHealth，代码无硬编码路径）。
- 克隆体：移除 `BlueHealth`，替换为同名 no-op `MarkedHealthMaskMarker`（保住 FSM CallMethod），按红/绿数量启用/隐藏，颜色行 Y 偏移与间距可配置（`Health.MarkedMaskSpacing` / `RedMaskRowOffsetY` / `GreenMaskRowOffsetY`，默认 [待实测]）。
- 切场景自动重装视觉宿主。

## 0.24.7-witch-grasp-aftershock - 2026-08-11

- 女巫不灭之握（`witch.cycle`，绿 10/10，10s 正计时）：满层后下一次普攻伤害 ×1.3、攻速 ×1.3（时间 ÷1.3）、攻击距离 ×1.3，攻击后 +1 绿血（`MarkedHealthService.GrantGreen`），随后清空。
- 女巫余震（`witch.aftershock`，绿 9/9，贴图 12.png，层数 >0 才显示）：缚丝治疗每 1 格血 +1 层（`MarkedHealthBridge.Classify` Bind 窗口），被攻击 -2 层；层数 >0 时冲刺（SharpShadow）伤害 ×1.5、下劈伤害 ×1.5（下劈按命中 Source 名称启发式，U 待探针）。
- `MarkedHealthService` 新增 `GrantGreen`（直接授予女巫绿血，调用方门控纹章）。

## 0.24.6-beast-predator-harvest - 2026-08-11

- 野兽掠食者（`beast.predator`，红 10/10，贴图 16.png，常驻图标）：10 秒正计时；满 10 后下一次蓄力攻击（`AttackTypes.Heavy`）伤害 ×1.2、命中时给 0.35s 无敌租约、回 1 血（溢出经 `MarkedHealthService` 转红血，需佩戴生质液瓶），随后清空计时。
- 黑暗收割（`beast.enhancement`）：不再常驻，只在强化计时进行时显示；击杀敌人 +4 秒强化（上限 10s）；强化期间受伤不再扣减/打断强化时长（`TakeDamage` Prefix 缓存 + Postfix 还原）；下劈（`Downspike.StartSlash`）突进阶段补 `downspikeInvulnerabilitySteps=15` 无敌帧。
- `IGameApi.AcquireInvulnerability` 正式接上 `InvulnerabilityLeaseService`（不再 no-op）。

## 0.24.5-white-hud-hunter - 2026-08-11

- 国王之魂 / 编织者之歌不再显示 HUD 图标（与 Ionia 一样只作被动效果载体）。
- 白色工具 HUD 图标整体再缩小到当前 0.85 倍（0.9 × 0.85 = 0.765）。
- 佩戴国王之魂或编织者之歌 → 全部佩戴的蓝/黄（3/3）工具等级 +1；两者都佩戴 → +3（`ToolLevelService.TemporaryOffset` 运行时投影，不写存档；白工具 1/1 不升级）。
- 工具 HUD 过滤：蓝/黄当前有效等级 <2 的基础工具不再显示（骰子由 DiceToolState 单独管理，专属变白工具仍显示）；白工具装备后常显 1/1。
- 猎手被动：除每 5 秒 -1 层外，被攻击再 -2 层；其他不变；原版专注状态仍由 `HunterVanillaComboPreserver` 保护，层数归 0 后才放行解除。

## 0.24.4-white-tool-catalog - 2026-08-11

- 新增 5 个白色被动工具（只能进白槽）：亡者之怒（Fury of the Fallen）、虚空之心（Void Heart）、蜂巢之血（Hiveblood）、国王之魂（Kingsoul）、编织者之歌（Weaversong）；贴图来自 `assets/` 对应 PNG，`tools/build.ps1` 自动部署到插件 Textures。
- HUD 图标：数量 1/1/1/1/1（Max=1）；圆环颜色 红/黑/黄/白/白；缩放对比电刑为正常贴图的 0.9 倍（图标世界宽度与电刑一致 = 1.28，缩放 0.9）。
- 艾欧尼亚：数量也是 1，但不再出现在 HUD 图标里（从工具图标目录排除）；装备后只作为被动门控生效。
- `WhiteToolSystem` 泛化：按 `WhiteTools.Specs` 批量注册；Ionia 保持上一版 PPU（200/0.9），5 个新工具 PPU = 宽/1.28。

## 0.24.3-white-slot-polish - 2026-08-11

- 白色槽位：y 从 4.5 调整为 4.2（用户确认）；追加后按位置最近邻重算全部槽位 Nav 导航，修复光标在白槽上按左右乱跑。
- 通用槽语义：`ToolItemManager.SetEquippedCrest(string)` Prefix 在切换纹章前把当前纹章白槽装备复制到目标纹章白槽，切换后 3 个白槽佩戴的工具保持不变。
- 白槽工具过滤：`InventoryToolCrestSlot.Type` getter 在手握蓝/黄/白工具时临时返回手持工具类型，使原版 PlaceTool 校验/置灰/同类型导航全部通过；`InventoryItemToolManager.CrestHasSlot` 同步认可白槽；红工具与技能仍被拒绝。
- 艾欧尼亚：Ionia 贴图 PPU 调整为 `200 / 0.9`，尺寸为上一版（直径减半后）的 0.9 倍。

## 0.24.2-auto-deploy-policy - 2026-08-11

- 按用户要求新增自动部署约定：代码修改完成并通过本地校验后，必须自动运行 `tools/build.ps1`（构建 + 部署 DLL/config/贴图到 `BepInEx\plugins\CrestsEvolve`），不再默认“只构建不部署”。
- 规则写入 Skill 5.1（仓库 `skills/crests-evolve/SKILL.md` 与已安装 `crests-evolve-dev/SKILL.md`），README 构建与部署说明同步更新；`-RunGame` 仍需用户明确要求。

## 0.24.1-white-slot-ux-fixes - 2026-08-11

- 白色槽位：3 个白色槽 y 从 2.2 上移到 4.5，避免与纹章重叠；`WhiteSlotInstaller` 改为幂等补齐（按缺失数量补到 3 个，不再每次 Awake 重复追加）。
- 艾欧尼亚：Ionia 贴图 `Sprite.Create` PPU 100 → 200，渲染直径减半（HUD 与背包一致）。
- 工具图标：装备工具至少显示 1/3（原逻辑读工具等级，默认 0 导致全部显示 0/3）；2/3、3/3 仍由升级等级叠加。
- 被动门控：`PassiveEffects` 除 `ToolEquipsChanged` 外，换纹章/切场景也重查 Ionia 是否佩戴，修复“装上艾欧尼亚被动仍不启动”。
- 存档对齐：`WhiteSlotInstaller` 把 `ToolEquips.Slots` 长度对齐到运行时槽位数（缺的补解锁空槽、多的裁掉），修复旧存档白槽/工具装备错位。

## 0.24.0-marked-health-system - 2026-08-10

- 生命血系统首版（SYS-HEALTH-001~010，纯逻辑+事件接线，游戏内未验证）：
  - `MarkedHealthService`：溢出治疗转红（野兽）/绿（女巫缚丝吸血），生质液瓶佩戴门控；红/绿上限 9；
    标记血按蓝→红→绿→紫顺序吸收伤害；换纹章转蓝（BEA-014/WIT-014）；坐椅/死亡清空（默认待确认）。
  - `BeastEnhancementHealTracker` + `MarkedHealthFeature`：BEA-003 配额耗尽后蓄力攻击（Charge 首段）回 1 格，
    配额默认 0=禁用，待 `RageHealTimeLeft` 探针。
  - `MarkedHealthBridge`：生质液瓶佩戴（`Health.LifebloodSyringeToolId`，默认 `Lifeblood Syringe`，U/E3）、
    `BindCompleted` 后 1s Bind 分类窗口、`RageHealTimeLeft` 反射探针。
  - `MarkedHealthVisualHost`：生命血贴图克隆挂点（`Health.MaskRowAnchor`/`MaskTemplateObjectName`），未启用。
  - `UiProjection` 增加红/绿/紫/蓝/碎面甲计数；`MarkedHealthNegotiator`（优先级 80）接入伤害协商。
  - 新候选绑定 `player.beast.heal-time-left`（`WarriorCrestStateInfo.RageHealTimeLeft`，U，`required:false`）。
- 本机验证：`dotnet build` 0 错误 0 警告；`dotnet test` 352 通过 / 0 失败；契约校验 PASSED（4 个既有警告）。
- 探针请求：`artifacts/probes/HEALTH-001/request.md`。

## 0.23.0-reaper-electrocute-subblade - 2026-08-10

- 电刑（`REA-001`，`reaper.charge`，红 3/3）：10s 基础 +1；模式 A/B 充能来源；满 3 层后 A=下一次普攻、B=下一次法术伤害清空并在玩家周围燃爆（`Reaper.Electrocute` 半径/倍率，默认 3m/3×，待实测）。
- 从刃（`REA-004~008/061`，`reaper.subblade`，红 3/3）：`OnSlashStarting` 后 0.20–0.30s 按火刀（cast 代理）+1、0.27–0.30s +3；层数 >0 时近战伤害 ×(1+2×火刀Buff加成)（攻击开始快照，REA-008）；3 层时拼刀/冲刺/蓄力消耗 3 层燃爆，普攻消耗 1 层不燃爆；火刀视觉 `HeroNailImbuement.SetElement(Fire)`（E1，待游戏内确认）。
- 新事件：`GameEventHub.AttackStarted`（`NailAttackBase.OnSlashStarting` Postfix）、`GameEventHub.Parried`（`HeroController.NailParry` Postfix）。
- 新能力：`IGameApi.SpawnPlayerExplosion` + `PlayerExplosionSpawner`（`Physics2D.OverlapCircleAll` + 公开 `HealthManager.Hit(HitInstance)`，E1 反编译；绑定 `player.explosion.apply`）。
- 新绑定（`required:false`）：`player.explosion.apply`、`player.tool.fire-imbue`；探针请求 `artifacts/probes/REA-001-061/request.md`。
- 删除未接线的旧 `ReaperFireBladeDriver`；`reaper.charge` Owner 改 `reaper-electrocute`。
- 待本机验证：燃爆投放、火刀窗口、伤害快照、拼刀/冲刺/蓄力消耗、火刀视觉与 Buff 叠加。

## 0.22.0-reaper-strong-icons - 2026-08-10

- 新增收割者强攻图标（`REA-060`，`reaper.strong`，黄，10/10）：强化剩余时间倒计时（`HeroController.ReaperState` E1 + `ReaperModeDurationLeft` E3/U）；强化中再次缚丝刷新并充能 3 次普攻；充能普攻丝球掉率 15/50/35、攻速 +20%（`AttackCycleSpeed.TimeFactor(1, 0.20)`），3 次后恢复原版；强化期间丝球自然消失/缚丝完成自动收集（`ObjectPool.AddSpawnedObject` + FSM 编辑，E3 候选）。
- 新增收割者从刃图标（`REA-061`，`reaper.subblade`，红，3/3）：装备收割者时持续显示，规则待补充。
- 图标系统：`StatusIconDefaults.CrestIconKeys` 扩展为每纹章多图标；`CrestPassiveIconDriver` 遍历列表显隐；贴图沿用 `Textures/9.png`、`Textures/11.png`（`assets/9-128px-Press_the_Attack_rune.png`、`assets/11-128px-Hail_of_Blades_rune.png`），`tools/build.ps1` 部署时自动复制。
- 新绑定（E3/U，`required:false`）：`player.reaper.bind.completed`（`HeroController.BindCompleted`）、`player.reaper.payout`（`GetReaperPayout`）、`player.reaper.state.mode`（`get_ReaperState`）、`player.reaper.bundle.probabilities`（`reaperBundleDrops`）；探针请求 `artifacts/probes/REA-060/request.md`。
- 新配置节 `Reaper.StrongAttack`：Enabled / ChargedAttackCount / AttackSpeedBonus / SilkDropProbabilities / AutoCollectEnabled。
- 待本机验证：全部新绑定解析、强化倒计时、充能掉率/攻速、丝球 FSM 自动收集。

## 0.21.0-wanderer-passive - 2026-08-10

- 漫步者正式被动落地（`Wanderer` 配置节，旧 `WandererTest` 停用）：
  - 每段非法术伤害 +1 层（上限 6）；新绑定 `enemy.damage.resolved`（`HealthManager.ApplyDamageScaling` Postfix）覆盖平A/蓄力/十字绣/工具/投射物/暗影冲刺/爆炸，法术与玩家外伤害不计层。
  - 每层攻速 +6%：`HeroControllerConfig.AttackDuration/AttackRecoveryTime/AttackCooldownTime/QuickAttackCooldownTime` 与 `HeroController.CurrentNailChargeTime/CurrentNailChargeBeginTime` Getter Postfix 除以 `1+0.06L`；不改 `QuickAttackSpeedMult`，避免与攻击时长抵消。
  - 满 6 层普攻距离 +25%（`NailAttackRangePatch` 默认乘数 2.0 → 1.25，并加 `WandererPassiveBridge.IsActive` 门控）。
  - 受击不打断；6 秒无伤害 -1 层、之后每 6 秒 -1；治疗/坐椅/死亡/换纹章/Ionia 卸载清零。
  - 层数 >0 时原版暴击强化/竖琴保持激活（`HeroController.get_IsWandererLucky` Postfix）；拼刀后第一刀必暴（`NailParry` Postfix 写 `WandererState.QueuedNextHitCritical`，连续拼刀不叠加）。
- 白骰图标：`StatusIconLedger.SetMax` 支持动态上限；`DiceToolState` 成为骰子图标唯一写者（`ToolEquipIconDriver` 跳过 Magnetite Dice）；佩戴 Ionia 时始终显示白色 12 格，漫游者纹章填当前有效暴击率（`WandererCritChance × GetLuckModifier`），其他纹章 0。
- `AttackEvent` 新增 `IsHeroDamage`（默认 true），漫步者只统计玩家造成的伤害。
- 完善 crests-evolve skill 与文档：架构地图更新（`EnemyDamageResolved`/漫步者补丁/白骰 SetMax）、`GAME_KEYS.md` 第 8/9/11/13 节与 `game-key-registry.json` 新增漫步者 E1 证据（`HealthManager` 伤害链、拼刀/排队必暴、攻速 getter、有效暴击率），新增 `agents/openai.yaml`；skill 通过 `quick_validate.py`。
- 待本机验证：`WandererCritChance` 真实值探针（反编译默认字段 1f）、蓄力 5 段/十字绣 4 段事件数、拼刀必暴效果、竖琴保持与白骰显示。

## 0.13.4-betterreaper-code-review - 2026-08-10

- 逐行核对 `工具/03_纹章直接相关mod/Silksong.BetterReaper-main_强化收割者纹章`（MIT，Clazex，v0.1.1）：确认硬直倍率、蓄力斩碰撞箱、丝团概率/速度/自动收集、强化到期/重复进入回血回丝、3 丝:1 血挡伤等实现。
- 发现 README 与代码偏差：`DownSlash New` / `DashUpper Slash` 主组件未乘 1.75（疑似复制粘贴 bug），`WallSlashDamager` 被 ×1.5 后再 ×1.75；已记入 `docs/02_代码参考.md`，待本机探针确认。
- 未改动 `src/` 代码。

## 0.20.1-hunter-passive - 2026-08-10

- 猎手被动效果填充：
- 原版连击表（`HeroController.HunterUpgState.CurrentMeterHits`）受击保护：层数 > 0 时 `TakeDamage` 不再清空原版连击表（Prefix 缓存 + Postfix 恢复），层数归 0 后恢复原版行为。
- 性能修正：取消每帧保活写入；改为只挂原版唯一清零点 `HeroController.ResetHunterUpgCrestState()` 的 Prefix——层数 > 0 时跳过清空，层数归 0 后放行（受击/换纹章共用此入口，无每帧开销）。
  - 进入 12 层后平A击中回血 1 格（`IGameApi.TryHeal` → `HeroController.AddHealth`），不超过上限由原版结算。
  - 5 秒无平A伤害 -1、每 5 秒 -1、平A击中 +1 并刷新递减 CD（沿用 `HunterComboDriver`）。
- 新增 `IGameApi.TryHeal(int, string)`；`HunterVanillaComboPreserver` 补丁挂在 `HeroController.TakeDamage`（Prefix+Postfix）。
- 原版“消失倒计时”字段未在 HeroController/PlayerData 中发现（只有 CurrentMeterHits），计时归零后的原版表现待游戏内确认。

## 0.20.0-white-tool-passives - 2026-08-10

- 白色工具类型（Needleforge 自定义颜色，非攻击型）：`WhiteToolSystem` 注册 White 色 + `Ionia` 工具（贴图 `assets/0-Ionia_Crest.png` → 插件 `Textures/Ionia.png`）；白色工具只进白色槽位。
- `WhiteSlotInstaller`：`ToolItemManager.Awake` 后给每个原版纹章顶部追加 3 个白色槽位（位置 (-1.5/0/1.5, 2.2)，类型 = White，未锁定），并尽量同步扩展存档 `ToolEquips` 槽位数。
- 被动佩戴门控：`PassiveEffects.PassivesActive` 全局标志，只有佩戴 Ionia 时被动效果与被动图标才生效；HUD 工具图标系统把白色工具一并纳入目录（`WhiteTools`）。
- 新增 `TeamCherry.Localization` 程序集引用（LocalisedString）。
- 槽位存档扩展与游戏内显示尚未运行验证，需重启后探针确认（白色槽是否出现在每个纹章顶部、Ionia 能否装备并激活被动）。

## 0.19.0-skill-update - 2026-08-10

- 更新 crests-evolve skill（仓库版 + 已安装 crests-evolve-dev 版）：
  - 新增“当前架构地图”：`Features/Passives/`（7 被动 + 管理器 + 总开关）、`Features/Tools/`（工具目录/等级/专属变白/骰子）、`Features/StatusIcons/`（账本/计时/克隆原生图标宿主）、`GameInterop` HUD 补丁与 tick/刷新桥。
  - 扩充游戏 Key 链：`ToolItemManager.IsToolEquipped`、`PlayerData.health/maxHealth`、`WarriorState.RageEffectTimeLeft`、`NailAttackBase.OnSlashStarting`、`TransformLayoutGrid`、EventRegister 工具行事件、`cast` 运行期绑定。
  - 更新 UI 流程（StatusIconProjection/克隆模板/网格排布/真实纹章 ID 显隐）与测试矩阵（DecayingStackCounter/ReaperChargeDriver/CrestCycleDriver/DiceToolState/ToolLevelService 等）。
  - `GAME_KEYS.md` 新增 13 节 HUD/被动工具 Key 表；`game-key-registry.json` 同步新增 E1 符号并清理已解析逻辑 ID。
- 两个 skill 均通过 `quick_validate.py`；仓库契约校验 PASSED。

## 0.18.0-tools-folder - 2026-08-10

- 黄/蓝工具统一收进 `Features/Tools/`：`BlueTools.cs` / `YellowTools.cs` 目录、`ToolCatalog.cs` 汇总、`ToolDefinition.cs`（含 2/3 级效果登记位）、`ToolLevelService.cs`（0~3 级）、`ToolExclusiveCrests.cs`（专属纹章变白）、`DiceToolState.cs`（骰子双模式）、`ToolEffectsOptions.cs`（配置）。
- 佩戴工具图标数量改为显示工具等级：2 级 → 2/3，3 级 → 3/3（等级由 `ToolLevelService.SetLevel` 写入，后续功能/配置接入）。
- 专属纹章变白：工具佩戴且当前纹章为专属纹章时圆环变白；骰子默认专属纹章为漫游者（`Tools.Dice.ExclusiveCrest` 可改）。
- 骰子双模式：黄色 8/8（每格 5% 格挡，默认满 40%）；白色 12/12（每格 1% 暴击，默认满 12%）；概率当前用配置默认值，后续接伤害管线。

## 0.17.0-passive-effects-folder - 2026-08-10

- 被动效果重构到 `Features/Passives/`：7 个纹章被动各一个文件（Hunter/Wanderer/Reaper/Beast/Witch/Architect/Shaman）+ `PassiveEffects` 管理器 + `IPassiveEffect` 接口；主开关 `Passives.Enabled=false` 时全部被动与图标不注册（回到原版），另有分纹章开关。
- 猎手连击提取为 `HunterComboDriver`（5s 递减），`HunterCrestModule` 只保留护符等级投影；Wanderer/Reaper/Beast/循环计时由对应 Passive 文件持有。
- 修复进游戏被动图标不显示：首次装备变化现在会发布初始 `CrestChanged`，且 `CrestPassiveIconDriver` 在切场景时重新按当前纹章应用显隐。
- 计时被动独立：Reaper 与女巫/建筑师/萨满循环计时不再因换纹章归零，持续运行直到满足各自清空条件；切换纹章时显示对应纹章的当前时间。

## 0.16.3-time-icon-system - 2026-08-10

- 猎手递减改为每 5 秒无平A伤害 -1；漫步者改为每 6 秒无伤害 -1（平A击中 +1 并刷新 CD）。
- 修复萨满/建筑师图标不每秒 +1：循环计时驱动改用游戏真实纹章 ID 匹配（Spell/Toolmaster），装备对应纹章时才激活计时。
- 时间图标系统补全：`StatusIconFeature.AddTimeIcon(key, owner, max, direction, holdAtEnd, gameCrestIds, clearOn)` 统一注册正/倒计时图标（自动挂 Tick 与可选清空条件），后续新图标直接调用；`StatusIconTimer` + `StatusIconTickRunner` 为底层。

## 0.16.2-combo-decay-and-beast - 2026-08-10

- 猎手/漫步者连击改为逐层递减：漫步者 6 秒无伤害 -1、之后每 3 秒 -1；猎手 4 秒无平A伤害 -1、之后每 3 秒 -1；平A击中 +1 并刷新递减 CD。
- 猎手/漫步者：缚丝治疗与坐椅子清零，被攻击不清零（漫步者 `WandererTest.ResetOnHeal=true`，`ResetOnDamage=false`）。
- 野兽强化：反编译确认 `HeroController.WarriorCrestStateInfo.RageEffectTimeLeft`（E1），新增 `BeastEnhancementDriver` 每帧读取并向上取整显示为格数（上限 10）。
- 新增 `DecayingStackCounter`（绝对时间排程逐层递减）与 `FeatureRuntime.Tick`（每帧驱动当前纹章模块）；`StatusIconTickRunner` 统一分发。

## 0.16.1-crest-icons-and-timers - 2026-08-10

- 修复被动图标不显示：`CrestIconKeys` 改用游戏真实纹章 ID（Hunter/Hunter_v2/Hunter_v3、Reaper、Wanderer、Warrior、Witch、Toolmaster、Spell）。
- 修复换纹章后工具佩戴残留：新增 `ToolEquipRefreshBridge`，换纹章/切场景后等一帧重扫真实佩戴信息。
- 收割者充能驱动：装备后 10 秒 +1 启动；模式 A（默认，配置 `Reaper.Mode=A/B`）：平A/技能各 +1、第 3 次平A清空；模式 B：技能 +1、平A +1、第 2 次技能清空。
- 女巫/建筑师/萨满循环计时：10 秒每秒 +1、满值保持；女巫平A清空、萨满技能击中清空、建筑师造成伤害清空；新增 `StatusIconTickRunner` 每帧驱动计时。
- 漫步者测试模式默认关闭治疗/受击清零（`WandererTest.ResetOnHeal/ResetOnDamage=false`），只保留攻击 +1。
- 野兽强化计时：仍为占位（缺少游戏内强化触发数据，需探针映射剩余时间）。

## 0.16.0-crest-and-tool-hud - 2026-08-10

- 被动图标改为“按当前纹章显示”：`CrestPassiveIconDriver` 在换纹章时只显示当前纹章对应的被动图标（猎人/收割者/漫步者/野兽/女巫/建筑师/萨满），其余隐藏。
- 被动图标参数按用户指定：颜色黄/红/黄/红/绿/蓝/蓝，数量 12/3/6/10/10/10/10；克隆模板改为中图标 N（`Tool Icon N`）。
- 注册全部黄/蓝工具图标（36 个）：中心用游戏内工具贴图（`game:tool:<id>`）、圆环用对应类型色（黄/蓝）、数量 3；佩戴该工具时显示并置数量 1，卸下/换纹章隐藏。
- 新增 `ToolEquipsChanged` 事件（由 `SendEquippedChangedEvent` 补丁发布，工具佩戴变化也会触发），驱动 `ToolEquipIconDriver` 刷新。
- `StatusIconLedger` 增加每图标 `Visible`（快照/投影/宿主同步），隐藏图标 `SetActive(false)`，由 `TransformLayoutGrid` 自动跳过并重排。

## 0.15.2-external-hud-textures - 2026-08-10

- 接入 7 张外部 128px PNG 贴图（`assets/` → `BepInEx/plugins/CrestsEvolve/Textures/1.png~7.png`），映射：1 猎人 / 2 收割者 / 3 漫步者 / 4 野兽 / 5 女巫 / 6 建筑师 / 7 萨满。
- 注册顺序调整为猎人→收割者→漫步者→野兽→女巫→建筑师→萨满，HUD 行按此顺序显示；亡怒图标保持默认关闭（未提供贴图）。
- 7 个图标默认启用并引用外部 PNG；外部贴图缩放按 0.7（与原版背包贴图回退一致），128px 在圆环内“正正好”。

## 0.15.1-hud-icon-scale-color - 2026-08-10

- 图标缩放对齐原版规则：`RadialHudIcon` 硬编码 HUD 贴图 1.4、背包贴图回退 0.7（长爪走背包回退 → 0.7，和燧石板等背包回退图标一致）；占位/外部 PNG 用 1.0。克隆原生图标时也应用该缩放。
- 颜色完全可配置：每个图标新增 `IconColor`（中心染色，默认 #FFFFFF），原有 `Color` 为圆环色；漫游者默认圆环色从绿色改为蓝色（长爪属 Blue 工具）。配置：`UI.StatusIcons.{key}.Color` / `.IconColor`。
- 为后续多图标注册铺路：`StatusIconEntryOptions` 已包含 Enabled/Max/ColorHex/Texture/IconColorHex，新增图标只需在 `StatusIconDefaults` 加一行 + 一个驱动。

## 0.15.0-wanderer-test-object - 2026-08-10

- 漫游者测试物件：装备漫游者时普通攻击 +1 连击（0→6，10 秒过期且攻击续期）；6/6 时普攻 X 轴距离 ×2（Postfix `NailAttackBase.OnSlashStarting`，视觉与命中框同步缩放）；治疗或受伤立即清零（测试规则，最终 WAN-001 可能不同）。
- 新增纯逻辑 `WandererEnhancementState`（IsEnhanced + 静态 Current 桥接补丁）；`WandererComboDriver` 订阅 `HealResolved` / `PlayerDamageAfter` 清零并同步强化状态。
- 新配置节 `WandererTest`：`Enabled`（true）、`RangeMultiplier`（2.0）、`ResetOnHeal`（true）、`ResetOnDamage`（true），正式规则落地后可整体关闭。

## 0.14.7-native-icon-clone - 2026-08-10

- 状态图标改为**克隆原版 `ToolHudIcon` 对象**（模板取工具行第一个原生图标，含中心贴图层级、双圆环、原生缩放/材质）：移除其驱动组件（ToolHudIcon / RadialHudSwitchModeSettings / EventRegister / EventResponder）后，只替换中心贴图为游戏工具贴图（如 `game:tool:Longneedle`），计数/颜色/填充由投影驱动。
- 视觉完全对齐原版：中心图标缩放、圆环贴图、明暗颜色均直接来自原版对象；克隆体仍作为 `Tool Icons` 直接子物体，由 `TransformLayoutGrid` 自动排布与显隐跟随。
- 克隆失败时回退到自定义构建（占位 + 生成圆环），并输出警告日志。

## 0.14.6-hud-ring-fix - 2026-08-10

- 圆环双层修复：状态图标现在有“背景环 + 填充环”两层（同原版 `RadialHudIcon` 的 radialImageBg/radialImage），空值 0/6 时背景环仍显示，不再整环消失。
- 亮度对齐原版：通过反射读取原版 `ToolHudIcon`（`RadialHudIcon`）的 active/inactive 颜色并复用，替换原来的固定灰。
- 默认只显示 `wanderer.combo`（长爪图标）：其余 7 个占位图标默认 `Enabled=false`（配置可开），避免工具行出现“不明所以的圆圈”；已同步更新运行配置。
- 行结构紧凑日志修正：不再把直接子物体误过滤成 `children=[]`。
- Patchwork 源码核查：其 HUD 相关代码仅为全局 `SpriteRenderer.sprite` / `Image.sprite` 贴图替换，无圆环/布局实现，未采用其代码。

## 0.14.5-hud-initial-projection - 2026-08-10

- 修复 HUD 宿主收不到初始投影：`StatusIconProjector.Refresh()` 原被 Revision 去重挡住（快照未变化时不会推送），改为强制推送当前快照；HUD 创建后立即渲染全部状态图标，不再需要等战斗事件。

## 0.14.4-hud-grid-integration - 2026-08-10

- 反编译确认 `Tool Icons` 使用 `TransformLayoutGrid`（`TransformLayout.OnTransformChildrenChanged` 自动重排全部激活子物体，间距 1.2，跳过隐藏子物体）。
- 状态图标改为**直接作为 `Tool Icons` 的子物体**：`HudStatusIconHost` 组件直接挂在原版行容器上，位置/排序/间距由游戏自身的 `TransformLayoutGrid` 管理，装备变化、增删图标、显隐切换都会自动重排；不再手动计算行尾坐标。
- 新增 `ToolRowLocator`：集中处理配置路径解析与自动搜索行容器（含完整场景路径支持）。
- 修复 HUD 创建晚于初始投影时图标不显示的问题：`StatusIconProjector.Current?.Refresh()` 在 HUD 宿主创建后立即拉取当前快照。
- 无原版行容器时保留 `CrestsEvolveHUDRoot` 回退布局（`ToolRowLayoutCalculator` 手动行尾）。

## 0.14.3-hud-row-dynamic - 2026-08-10

- 行尾动态布局：新增纯逻辑 `ToolRowLayoutCalculator`（原版图标间距自动测量、钳制 0.5~3、行尾起点与 y 对齐），`HudStatusIconHost` 改为每次重排时动态测量 `Tool Icons` 容器内所有激活图标并排到整行末尾。
- 重排触发扩展：`TOOL EQUIPS CHANGED`、`POST TOOL EQUIPS CHANGED`、`TOOLS APPEAR`、投影 Revision 变化。
- 探针增强：HUD 创建时打印 `Tool Icons` 容器组件与全部子对象（name/layer/active/pos/scale/组件），装备变化时打印紧凑行结构；`RowAnchor` 配置支持完整场景路径（`_GameCameras/HudCamera/.../Tool Icons`）。
- 待用户探针：装备熔岩钟（Magma Bell）、花环（Maggot Charm）、储备缚丝（Reserve Bind）并切换纹章，确认动态工具子结构后把 `RowAnchor` 默认值落定。

## 0.14.2-hud-native-tool-icons - 2026-08-10

- 行锚点修正：自动搜索优先选“包含多个 ToolHudIcon 的容器”（`Hud Canvas/Tool Icons`），把状态图标挂在容器内、排在最后一个原版图标之后并按实测间距排布，避免重叠。
- 图标视觉原生：圆环贴图复用原版 `ToolHudIcon` 的 `Image.sprite`（取不到才用运行时生成环）。
- 游戏内工具贴图回退链修正：`GetHudSprite(Default)` 为 null 时按游戏 `ToolHudIcon` 的规则回退 `InventorySpriteModified` → `InventorySpriteBase`（长爪 `Longneedle` 走此路径），并记录实际来源与工具类型。
- 说明：原版 HUD 工具行固定 3 个 `ToolHudIcon`（Up/Neutral/Down），Needleforge 注册工具不会增加 HUD 槽位；状态图标继续由 `HudStatusIconHost` 追加在行尾，但视觉与布局对齐原版。

## 0.14.1-hud-row-anchor - 2026-08-10

- 运行期探针确认：技能 action `cast` 绑定成功；原版工具行位于 `Bind Orb` 上级兄弟节点（非 `BindOrbHudFrame` 子树）。
- `HudStatusIconHost` 增加自动锚点搜索：在 HUD 祖先子树内找 `ToolHudIcon` 或名称含 Tool 的行容器，把 `CrestsEvolveHUDRoot` 挂到行尾；找不到才回退 `FallbackOffset`。
- 探针输出增强：追加打印 `Bind Orb` 父级/祖父级直接子对象名称，便于必要时手动填 `RowAnchor`。
- `StatusIconTextureService` 增加游戏内贴图源 `game:tool:<内部工具 ID>`（`GetToolByName` + `GetHudSprite`）；漫游者连击图标 `wanderer.combo` 默认贴图改为长爪（内部 ID `Longneedle`）。

## 0.14.0-hud-status-icons - 2026-08-10

- 新增 HUD 状态圆环图标系统：纯逻辑 `StatusIconLedger` / `StatusIconTimer` / `AttackSkillWindow`；`StatusIconProjection` 投影；自建 `CrestsEvolveHUDRoot`（Harmony Postfix `BindOrbHudFrame.Awake`）；`HudStatusIconHost` 复刻原版“中心图标 + 圆环”视觉（SpriteRenderer + UI.Image Radial360）。
- 贴图：运行时占位图 + `BepInEx/plugins/CrestsEvolve/Textures/{key}.png` 外部覆盖；`game:` 来源预留探针。
- 注册 8 个图标（亡怒/猎人/漫步者/收割者/野兽/女巫/建筑师/萨满），配置节 `UI.StatusIcons`（Max/Color/Texture/Enabled/RowAnchor/Spacing 等）。
- 真实接线：亡怒（`RageStateMachine` + `player.health.get/maxhealth.get` 字段绑定，失败回退事件推算）；猎人连击；漫步者通用连击；收割者火刀 0.2s 窗口（`SkillUseSignalSource` 原生输入探针，候选 `cast`）。
- `config/game-bindings.json` 新增 `fields` 段与 `player.health.get` / `player.maxhealth.get`；`DynamicPatchResolver` 支持字段解析。
- 探针请求：`artifacts/probes/SYS-UI-010/request.md`（HUD 行锚点、技能 action、血量绑定）。
- 本机验证：`dotnet build` 0 错误 0 警告；`dotnet test` 240 通过 / 0 失败；契约校验 PASSED（4 个既有警告）。游戏内运行未验证。

## 0.13.5-mod-reference-docs - 2026-08-10

- 新增三篇 mod 参考文档（多 agent 并行产出，覆盖项目 `工具/` 归档 + 夸克 `Downloads/丝之歌mod/` 双来源，共 55 个 mod 条目）：
  - `docs/06_参考_01类库等工具mod.md`（13 条）：Needleforge/FsmUtil/Prepatcher 前置依赖与 API 陷阱（`CrestData.AttackConfig` 已 Obsolete → `Moveset.HeroConfig`；纹章显示名依赖 I18N sheet）、三库版本下限矩阵、许可证风险。
  - `docs/07_参考_02特殊功能玩法mod.md`（约 28 条，P1 十三项/P2 二十三项）：ScuttleAttacks 完整调用链（FUT-CHARM-005 点名参考）、换纹章 API 三路线对照（SwapCrestOnHit/AltCrests/CrestSelector）、十字绣机制两份证据（SYS-TOOL-010 绑定候选、FUT-SKILL-002）、GunZ 17 个动作判定补丁清单等。
  - `docs/08_参考_03纹章直接相关mod.md`（17 条）：CrestOptimizer Getter Postfix 模式映射 HUN-002/BEA-004/WIT-005；BetterReaper 收割者机制（含 Transpiler 范例）；GamblerCrest Needleforge 自定义纹章调用链；Truinto 许可证更正（实为 MIT NON-AI，禁止 AI 训练）。
- 未改动 `src/` 代码。

## 0.13.4-hud-ui-research - 2026-08-10

- 反编译落库：`工具/反编译-2026-08-10_HUD工具UI/`（`RadialHudIcon`、`ToolHudIcon`、`DeliveryHudIcon`、`HudCanvas`、`HudGlobalHide`、`HudScalePositioner`、`BindOrbHudFrame`、`GlobalSettings.UI`、`ToolUsageCounter` 等；SHA-256 `70713BB2...7114BB`）。
- 确认游戏原生“工具圆环 HUD”机制：`RadialHudIcon` 基类 + `ToolHudIcon` 实现；圆环颜色来自 `UI.GetToolTypeColor(ToolItemType)`（红/蓝/黄/白），数量来自 `PlayerData.GetToolData(name).AmountLeft / ToolItemManager.GetToolStorageAmount`。
- 确认 Needleforge 0.9.0 已有 HUD 挂点（`BindOrbHudFrame.Awake` Postfix → `NeedleforgeHudRoots` / `{crest}HUDRoot`）与自定义工具贴图 API（`AddTool/AddToolColor/AddToolSlot`、`HudFrameData.Root/OnRootCreated/Coroutine`）。
- 整理导入自定义贴图到工具/HUD 的参考：NeedleArts、GamblerCrest、Patchwork、hkss-mods（DashCooldownRadial）、Character Attached HUD。
- docs 同步：`docs/01` 当前状态、`docs/03` 12.2 `SYS-UI-001~005`、`docs/02` 8.5、`查证笔记.md` 1.7~1.10。未改动 `src/` 代码。

## 0.13.3-gameadjustments-analysis - 2026-08-10

- 分析 Thunderstore `taffy520/GameAdjustments 1.3.8`（`工具/游戏调整GameAdjustments.blob`，Core.dll SHA-256 `5C705F8C1C479FDD4F357153C5ACAC1A12E2821910F98C0B117DB210A40A365D`）：整理 70+ 个 Harmony 补丁目标（丝线/货币/工具/常驻工具/回血回丝/冲刺跳跃/蓄力攻击/漫游者暴击/幸运骰/换纹章等）。
- 结论：该包无许可证且只有 DLL/反编译文本，只能作 E3 行为参考与绑定候选，不复制代码；已同步 `docs/01_开发计划.md` 与 `docs/02_代码参考.md` 8.3。
- 未改动 `src/` 代码。

## 0.13.2-crests-dev-xlsx - 2026-08-10

- 新增 `丝之歌纹章进化.xlsx`（仓库根目录，工作表「纹章功能开发」）：217 条功能条目，覆盖 10 个纹章 + 系统（护符/工具升级）+ 后续拓展 + 长期拓展；列为 Feature ID / 纹章 / 功能分类 / 功能描述 / UI 参考 / 实现状态 / 备注，样式与工具 xlsx 一致（微软雅黑 Light 14、深蓝表头、细边框、居中换行、状态底色）。
- 数据源为 `docs/03_功能整合.md`（唯一需求源）；实现状态以 md 为准，备注列补充代码实际进展（HUN-002/003/004/030、MOT-001~006、BEA/WIT-014、ARC-034 等已在代码中实现的条目）。
- 新增 `tools/gen_crests_xlsx.py`：md 更新后重跑即可重新生成 xlsx；未改动 `src/` 代码。

## 0.13.1-tool-data-xlsx - 2026-08-10

- 新增蓝/黄工具对照表 `丝之歌工具进化.xlsx`（仓库根目录）：第1列序号/内部ID/本地化Key，第2列中英文名，第3列留空，第4列详细功能与数值；来源 hollowknight.wiki（Localisation CODEname/ZHname + Usefulness），内部 ID 沿用 ItemChanger 清单。
- 更新 `丝之歌工具进化.xlsx`：第3列嵌入 36 张 hollowknight.wiki 工具图片；同步用户新增的 E/F（等级2/等级3功能）列格式（微软雅黑 Light 14、浅蓝/浅黄底、细边框、居中换行），内容留待填写。
- `查证笔记.md` 新增第 6 节记录表格位置与来源；未改动 `src/` 代码。

## 0.1.0-architecture

- 根据原始文档建立五个核心开发文件。
- 建立完整 Feature ID 需求目录和原文机器可读归档。
- 建立核心状态、伤害、丝线护盾、标记血、输入、资源事务和动态绑定示例。
- 建立十个纹章模块的注册骨架。

## 0.2.0-crest-quick-switch-integration
- Added `CrestQuickSwitchIntegration.cs` as an internal overhaul feature rather than a second BepInEx plugin.
- Native `inputActions` now provide the modifier and four directions; fixed `KeyCode`/raw-axis fallbacks were removed.
- Added queued dash switching, dash settle frames, pre/post swap dash normalization, and horizontal velocity cleanup.
- Corrected and made the legacy all-crests bench replenish behavior opt-in.

## 0.3.0-agent-skill - 2026-08-02

- 新增标准 Agent Skill 与根目录 `AGENTS.md`。
- 新增机器可读和人工可读游戏 Key 注册表，区分 E0/E1/E2/U 证据。
- 新增冲刺换纹章软锁安全协议、输入 Action 探针、FSM/资源探针流程。
- 新增 Agent 任务模板、绑定报告模板和静态契约检查器。
- 强化“禁止固定物理键、禁止猜绑定、单一换纹章所有者、资源事务与存档安全”约束。

## 0.4.0-project-cleanup - 2026-08-08

- 精简仓库：新增 `.gitignore`（bin/obj/.vs），从 git 移除 `src/CrestsEvolve/obj` 构建产物，删除过时 `FILE_MANIFEST.txt` 与 `VALIDATION.txt`。
- 新增 `tools/build.ps1`：一键 `dotnet build` 并部署 DLL/配置到 `BepInEx/plugins/CrestsEvolve/`；需要 `-GamePath` 提供本机丝之歌安装目录（引用 `Assembly-CSharp.dll`），尚未本机验证。
- 修复已确认的工程级编译错误：移除无效 `using GlobalSettings;`，补充 `System.Text.Json` 包引用与 `IsExternalInit` polyfill。
- 任务交接方式改为只更新 `docs/01_开发计划.md` 与 `docs/03_功能整合.md`（外加 `CHANGELOG.md`），不维护单独接手文档；已同步仓库 Skill 与 Codex `crests-evolve-dev` Skill。

## 0.4.1-game-reference - 2026-08-08

- 接通本机丝之歌引用：`Directory.Build.props` 默认 `SilksongPath`，csproj 自动引用 `Hollow Knight Silksong_Data\Managed\Assembly-CSharp.dll`（`Private=false`），VS 打开项目即可见。
- 修复首次真实编译暴露的问题：`UnityClock` 改用 `UnityEngine.Time.timeAsDouble`；恢复 `using GlobalSettings;`（`Gameplay` 类位于该命名空间，已由本机程序集元数据确认）。
- `tools/build.ps1` 修正游戏数据目录路径；新增 `-RunGame`（备份旧日志 → 启动游戏 → 跟踪日志）。
- 本机验证：Debug 编译 0 错误 0 警告，DLL 与 config 已部署到 `BepInEx\plugins\CrestsEvolve\`。

## 0.5.0-phase0-environment - 2026-08-08

- 完成 Phase 0 环境冻结：生成 `artifacts/environment-report.md`、插件清单、Managed 程序集清单、BepInEx.cfg 副本与日志尾部快照。
- 记录本机事实：Steam BuildID 22479045、Unity 6000.0.50f1、BepInEx 5.4.23.4、Mono；Needleforge 本机 0.8.1（与 skill 基线 0.9.0 不一致，以本机为准）。
- 备份现有存档到 `Documents\SilksongSaveBackups\`（不入库）。
- 待办：启动游戏验证无 Mod 加载、CUEP 可用性、创建独立测试存档、Phase 1 绑定报告。

## 0.5.1-phase1-prep - 2026-08-08

- 首次启动发现并修复：`PluginVersion` 由非法的 `0.1.0-architecture` 改为 `0.1.0`（此前被 BepInEx 跳过加载）。
- 备份并禁用 14 个第三方 mod 到 `BepInEx\plugins_backup-20260808-140701\`（含旧的 Crest Key Directions V5/V2、Needleforge 0.8.1、QueenCrest、全能增强模组等），保留本项目、CUEP、UnityExplorer、ConfigurationManager。
- 重新构建并部署插件；待用户再次授权启动游戏验证加载与 `binding-report.json`。

## 0.6.0-project-rename - 2026-08-08

- 项目名称统一为 `CrestsEvolve`：程序集、根命名空间、csproj（`src/CrestsEvolve/CrestsEvolve.csproj`）、插件 GUID（`local.crestsevolve`）与显示名、部署目录（`BepInEx\plugins\CrestsEvolve\`）、仓库 Skill（`skills/crests-evolve`）全部重命名。
- 旧部署目录 `BepInEx\plugins\SilkCrestOverhaul` 已移入 `plugins_backup-20260808-140701\SilkCrestOverhaul-old`。
- 重新构建部署成功（0 错误 0 警告）；契约校验标题与路径同步更新。

## 0.7.0-phase3-core-tests - 2026-08-08

- 新建 `tests/CrestsEvolve.Core.Tests`（xUnit，net10.0）：覆盖 TimedStackCounter、DamagePipeline、SilkShieldPolicy、MarkedHealthPool/HealthConversionService、ResourceLedger/VirtualToolService、InputChordRouter、InvulnerabilityLeaseService、CrestRuntimeState、CrestSwapQueue，共 62 个测试。
- 新增纯逻辑 `Core/State/CrestSwapQueue.cs`（按 CREST_SWITCH_SAFETY 协议：单一请求、覆盖保留 Dash 标记、稳定帧/超时/取消），供 `CrestQuickSwitchIntegration` 后续迁移使用。
- 本机验证：`dotnet test` 62 通过 / 0 失败；契约校验 PASSED（2 个既有警告不变）；插件 `CrestsEvolve 0.1.0` 游戏内加载成功。

## 0.8.0-phase2a-core-events - 2026-08-08

- 修复插件游戏内启动崩溃：`System.Text.Json 8.0.0.0` 找不到且其 8.x 在游戏 Mono 上 VTable 崩溃（还会破坏游戏自带 Newtonsoft.Json.UnityConverters 初始化）。改用游戏自带 `Newtonsoft.Json.dll`（Managed 目录，`Private=false`），部署脚本清理旧 System.Text.Json 依赖，csproj 移除该包。
- 修复 `GameBindingConfig` 反序列化大小写敏感问题：手写小写 JSON 此前绑定不上（Newtonsoft 默认大小写不敏感）。
- `tools/build.ps1` 把 `config/game-bindings.json` 同时部署到插件目录和 `BepInEx\config\CrestsEvolve\`（代码实际从后者读取）。
- 新增 Phase 2A 核心事件闭环：`GameInterop/GameEventPatches.cs` 动态解析并安装 7 个薄补丁（`NailHitEnemy` 攻击、`TakeDamage` 受伤前/后、`AddHealth` 治疗请求/结算、`AddSilk`/`TakeSilk` 丝线增减），只采集发布事件，不消费/取消原版行为；失败仅禁用对应事件。
- `config/game-bindings.json` 删除方法占位符，填入 7 个 E1 绑定（本机 Steam BuildID 22479045 反编译签名；嵌套枚举用 `+` 全名）。
- 新增 `AttackKindMapping`（`AttackTypes` → `AttackKind`）及 9 个单元测试；`dotnet test` 71 通过。
- 本机验证：7 个绑定对真实 `Assembly-CSharp.dll` 反射解析全部 resolved；游戏内启动干净（无 TypeLoad/FileNotFound），`binding-report.json` 生成且 7/7 resolved；`TraceEvents=true` 下 `SilkChanged` 已实时输出。攻击/受伤/治疗事件待游戏内实际操作确认。

## 0.9.0-architecture-refactor - 2026-08-08

- 新增轻量服务容器 `Core/Infrastructure/ServiceContainer`，日志/配置/Harmony/事件/时钟/绑定/解析器/游戏 API/UI 投影/Needleforge 适配器全部登记；`ModBootstrap` 不再手工层层传参。
- 拆解 1165 行 `CrestQuickSwitchIntegration`：`NativeInputAdapter`（输入）、`HeroReflectionCache`（反射缓存）、`DashSafetyPolicy`（纯逻辑安全帧）、`CrestNameProvider`（纹章名映射）、`CrestSwitchService`（唯一切换事务）、`CrestQuickSwitchPatches`（薄补丁）；门面只做配置与输入编排，行为不变。
- 统一生命周期：新增 `ResetReason`，`ICrestModule.Reset(reason)`；`FeatureRuntime` 订阅换纹章/坐椅/受伤/死亡/场景事件按原因分发，替换“死亡=简单重激活”。
- 事件补丁声明式化：`GameEventPatches` 改为绑定表循环安装；新增 Phase 2B 五类事件（纹章变化/敌人死亡/坐椅/玩家死亡/场景变化），绑定 12/12 resolved。
- Needleforge 接线：安装 FsmUtil 0.3.17 与 PrepatcherPlugin 1.4.0 进游戏；csproj 引用已安装的 Needleforge.dll 及依赖；`NeedleforgeAdapter` 实装（GUID 检测 + AddCrest/AddTool/AddToolColor/GetToolDataByName）。
- UI 投影接上：`UiProjection` 增加 `Revision`，新增 `LogUiPresenter` 默认消费投影。
- 本机验证：`dotnet test` 90 通过 / 0 失败；契约校验 PASSED（4 个警告：3 个迁移代码空 catch + 绑定占位符）；游戏内四个插件（CrestsEvolve/Needleforge/FsmUtil/Prepatcher）全部加载，12 个事件补丁安装成功，`SceneChanged`/`BenchRested`/`SilkChanged`/UI 投影已实时输出。

## 0.10.0-balance-center - 2026-08-08

- 新增数值中心：`Core/Balance` 纯数据 options（Hunter/SilkMother/Safety）带默认值与范围校验；`Features/BalanceBinder` 从 BepInEx ConfigFile 按 `Hunter`/`SilkMother`/`Safety` 分节绑定（F1 可调），非法值回退默认并告警；`balance.example.json` 降级为人类可读数值表（schemaVersion 2，含 `[待实测]` 标注）。
- 猎手模块接入数值中心：连击时长/6 层/12 层阈值/护符偏移/超级亡怒数值全部来自 `HunterBalanceOptions`；新增 `Hunter.Enabled` 启动条件，关闭后不订阅攻击事件。
- 复用落地：从 CrestOptimizer（MIT）复制“F1 配置数值表”结构思路，版权声明写入 `THIRD_PARTY_NOTICES.md`；BetterReaper（MIT）数值线索写入 docs/02；GPL/无许可证源保持行为级参考，不复制。
- 本机验证：`dotnet test` 新增 18 个（Balance 校验 11 + 猎手模块 4 + 其余），预计 108 通过；待最终跑数确认。

## 0.11.0-horizontal-systems - 2026-08-09

- 横向共享系统第一批（纯横向，先系统后纹章）：
  - 亡怒框架：`Core/Rage/RageStateMachine` + `IRageBehavior` 策略钩子 + 通用规则（一格面具进入、超级亡怒 = 1 血 + 无碎面甲 + 无蓝血、`上+治疗` 手动），不接纹章。
  - 护符增强框架：`CharmEnhancementRegistry`（注册/激活/离开恢复）+ 特殊槽位 `SpecialCharmSlots` + `ITemporaryCharmLevelProjection`；骰子样例 `DiceCharmEnhancement`（HUN-030，等级 3/5/7% + 强化 +1/+2%）。
  - 伤害协商：`DamageNegotiationService`（取消/扣丝/原伤害三分支）+ `InvulnerabilityNegotiator` + `SilkShieldNegotiator`；`TakeDamage` Prefix 可取消或改写伤害；`ReflectionGameApi` 实装 `CurrentSilk`/`TrySpendSilk`/`AddSilk`（走 E1 绑定方法）。
  - 攻击/暴击/Buff：`CritChanceModifier` + `PityCritCounter`/`PityCritModifier`（保底暴击）+ `IRandom`/`UnityRandom` + `BuffState`（火刀/毒刀/蜜酿：时长/层数/过期/消耗）。
  - 生命与工具：`MarkedHealthPool.ConsumeAll`（切换纹章转换用）；`Magazine` 弹夹念珠守恒事务（装填/消耗/卸载全额归还）。
  - UI/输入：`UiProjection` 增加护符临时等级/丝线护盾/亡怒剩余字段；`InputChordRouter` 增加 `上/下+治疗`、`蓄力+治疗` 组合键助手。
- 本机验证：`dotnet test` 166 通过 / 0 失败（新增 58）；契约校验 PASSED（4 个既有警告）；构建 0 警告；已部署到游戏插件目录。

## 0.12.0-horizontal-2 - 2026-08-09

- M0：提交 0.11.0 及之前全部工作为干净基线（commit 72390f1）。
- 生命资源系统：`Core/Health/MarkedHealthLedger`——红/绿/紫/蓝四池 + 碎面甲恢复计数（3 点=1 次，上限 9）；`TransferMarkedToBlue()`（切换纹章红/绿/紫转蓝血，BEA-014/WIT-014）、`ResetTransient()`；负数/上限/余数钳制。
- 虚拟工具系统：`Core/Resources/VirtualToolInventory`——虚拟库存（不改原版 ToolItemManager）、`TryConsume/Add/Replenish`、`ToolShortage`/`ToolReplenishRequested` 事件；`VirtualToolService.TryUseVirtual`（虚拟库存 + 资源事务 + 动作失败/异常自动归还，库存守恒）。
- 丝线承伤接线：`Core/Combat/SilkShieldStateService`——`SetActive(source)` 由未来 MOT 模块调用，`ModBootstrap` 把 `SilkShieldNegotiator.IsActive` 改为读取该服务（纯横向默认关闭，游戏内行为不变）。
- Balance 中心补 `Health`/`Tools` 分节（标记血上限、碎面甲、弹夹容量、补给目标），走 `BalanceBinder` 校验。
- 本机验证：`dotnet test` 200 通过 / 0 失败（新增 34）；契约校验 PASSED（4 个既有警告）；构建 0 警告；部署成功。

## 0.13.0-tool-upgrade-system - 2026-08-09

- 反编译证据落库：`工具/反编译-2026-08-09/`（ToolBase/ToolItem/ToolItemsData/ToolItemManager/ToolCrest/ToolCrestsData/GlobalSettings.Gameplay/PlayerData/ToolItemType），根目录新增 `查证笔记.md`，Skill 4.1 写入反编译产物存放规则（仓库版与 crests-evolve-dev 版已同步）。
- 工具升级系统（SYS-TOOL-001~004）：`Core/Tools/ToolUpgradeService` 按颜色解析伤害/弹药/费用/冷却倍率并钳制；等级只存运行时内存，不写 `PlayerData.Tools`；`ToolUpgradeFeature` 按配置在换纹章/坐椅子/死亡/切场景时重置。
- 数值中心扩展：`Tools.Upgrades.*` 配置节（BepInEx F1），全部默认值标记 [待实测]；`balance.example.json` 同步。
- GameInterop：`IGameApi.TryGetToolColor`（`ToolItemManager.GetToolByName` -> `ToolItemType` -> `ToolColorKind`）；`config/game-bindings.json` 新增 `tool.catalog.list` / `tool.lookup` / `tool.data.get` / `tool.data.set` / `tool.replenish` 候选绑定。
- 待探针：`SYS-TOOL-011` 工具使用/补弹事件入口尚未接线；`SYS-TOOL-012` 升级等级来源待用户确认。
- 本机验证：`dotnet test` 212 通过 / 0 失败（新增 12）；契约校验 PASSED（4 个既有警告）；构建 0 警告。

## 0.13.0-reference-library-organization - 2026-08-09

- `工具/` 参考库整理：按 `01_类库等工具mod` / `02_特殊功能玩法实现mod` / `03_纹章直接相关mod` 三类归档，所有第三方参考 Mod 目录名追加中文翻译（原英文名保留，便于溯源）。
- `docs/02_代码参考.md` 新增“本地参考优先级索引”（P0 开发必需 / P1 高价值参考 / P2 辅助扩展），并更新本地路径。
- 本次为目录整理与文档更新，未改动 `src/` 代码；契约校验结果保持不变（4 个既有警告）。
