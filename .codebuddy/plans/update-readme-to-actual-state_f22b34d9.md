---
name: update-readme-to-actual-state
overview: 根据项目当前实际进展（约 50% 完成，版本 0.58.9，704 项测试通过）重写 README.md，使描述与代码库现状一致。
todos:
  - id: rewrite-readme-intro
    content: 重写 README 开篇与定位：改为"开发中期、已具备大量可玩功能的 Mod"，说明 50% 完成语义，更新版本号（0.58.9）与测试规模（704）
    status: completed
  - id: update-dir-overview
    content: 按当前实际结构重写目录概览与源码分层（Features/Passives、Tools、StatusIcons、Rage、Health、GameInterop/Patches）
    status: completed
    dependencies:
      - rewrite-readme-intro
  - id: update-features-section
    content: 将"当前可直接使用的部分"改写为已实现功能清单（纹章被动、工具等级/白槽、亡怒、标记血、HUD 图标、快捷切换、工具专属功能），并标注待游戏内验证项
    status: completed
    dependencies:
      - rewrite-readme-intro
  - id: update-workflow-and-retain
    content: 更新"建议工作流"为当前状态（批量游戏内验收、统一未决问题、继续垂直切片），保留文档阅读顺序、Agent Skill/契约校验、构建部署命令与架构原则段落
    status: completed
    dependencies:
      - update-dir-overview
      - update-features-section
---

## 产品概述

本项目是一个《空洞骑士：丝之歌》"纹章强化"大型 BepInEx Mod（CrestsEvolve），已处于开发中期（约 50%）。当前 README 仍将项目描述为"架构骨架/非成品 Mod"，并指向早已过时的 Phase 0-2 工作流，与项目实际状态严重不符。本任务是根据项目真实进展重写 README，使其准确反映开发现状、已实现功能、当前架构与工作流。

## 核心功能

- 重写开篇定位：从"架构开发包/骨架"改为"处于开发中期、已具备大量可玩功能的 Mod"，并说明"50% 完成"的含义（大量纹章与工具已接线，但仍有游戏内验证项、U 级探针与未决问题待处理）。
- 更新目录概览：按当前实际结构组织（Features/Passives、Features/Tools、Features/StatusIcons、Features/Rage、Features/Health、GameInterop/Patches 等），替换旧的分层示意。
- 更新"当前可直接使用的部分"：改为已实现功能清单——7 个纹章被动 + 丝母、全部 36 个蓝/黄工具等级与白槽功能、亡怒（普通 + 超级亡怒/亡怒plus）、标记血（野兽红/女巫绿）、HUD 状态图标系统、快捷换纹章与白槽/白工具、工具专属功能（储备缚丝、碎面甲、记忆晶石等）。
- 更新"建议工作流"：从"Phase 0-2"改为当前状态（批量游戏内验收、统一未决问题清单、继续剩余纹章垂直切片）。
- 更新版本号与测试数量引用（当前 0.58.9，`dotnet test` 704 通过 / 0 失败）。
- 保留原有价值内容：文档阅读顺序、Agent Skill 与契约校验命令、构建与部署命令（build.ps1 -SkipCopy/-RunGame）、架构分层原则与"单一所有者"约束。
- 状态与交接信息仍由 `docs/01_开发计划.md` 与 `docs/03_功能整合.md` 维护，README 只做概览性说明。

## 技术方案

本任务为纯文档更新，不涉及代码、配置或资源修改，不改变任何可执行逻辑，因此不需要新增技术组件、不需要架构设计或目录结构调整。仅需依据已核实的事实重写 `README.md`。

### 关键事实依据（已核实）

- 版本：CHANGELOG 最新为 `0.58.9`（2026-08-12），`dotnet test` 704 通过 / 0 失败，契约校验 PASSED（4 个既有警告），已构建部署。
- 源码结构（`src/CrestsEvolve/`）：`Bootstrap/`、`Core/`（48 个 .cs）、`Features/`（Passives 17、StatusIcons 28、Tools 56、Rage 11、Health、CrestSwitching、Crests）、`GameInterop/`（含 `Patches/` 55 个补丁文件、Binding/Input/Reflection/CrestSwitching）、`Patches/`、`UI/`、`Plugin.cs`。
- 架构地图（SKILL.md）：被动门控（PassiveGate/PassiveCrestIds/IPassiveEffect）、工具（ToolLevelService/ToolEffectSpec/WhiteToolSystem）、状态图标（StatusIconLedger/StatusIconFeature/HudStatusIconHost）、亡怒（RageFeature/RageStateMachine/IRageBehavior/RageToolBridge）、标记血（MarkedHealthService/BlueHealthTintBridge/MarkedHealthGamePatches）、快捷切换（CrestSwitchService 等 6 组件）、事件（GameEventHub：CrestChanged/ToolEquipsChanged/EnemyDamageResolved）。
- 构建部署：`tools/build.ps1`（默认构建+部署，`-SkipCopy` 只构建，`-RunGame` 构建+部署+启动游戏+跟踪日志），`Directory.Build.props` 的 `SilksongPath` 自动引用游戏 Assembly-CSharp.dll。

### 实施注意事项

- README 属于仓库文档，写入 `docs/01` 与 `docs/03` 的交接规则不要求 README 承载详细状态；README 仅做入口概览，避免与 docs 重复维护导致漂移。
- 用词需符合仓库证据等级约定：对"已接线但未经本机游戏内验证"的功能明确标注"待游戏内验证"，不声称"已完成"；U 级探针与未决问题指向 `docs/01`/`docs/03`。
- 不新增"已完成 50%"之类的虚构进度数字来源，进度描述以已实现功能清单 + 待办（游戏内验收、未决问题、剩余纹章垂直切片）为准。

本任务为文档改写，不涉及新的 UI 设计或界面改动，无需生成设计说明。

## Agent 扩展

本任务无需调用代码库图谱、浏览器、文档生成等扩展能力，仅需基于已读取的文档与目录事实重写 README 即可。不额外使用扩展。