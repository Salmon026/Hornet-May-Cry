# Changelog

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
