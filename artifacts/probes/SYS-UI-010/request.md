# SYS-UI-010 探针请求：HUD 行锚点 / 技能信号 / 血量字段绑定

日期：2026-08-10
目的：把 HUD 状态图标系统从“回退布局 + 候选绑定”升级为已验证绑定。

## 需要用户在游戏内执行

1. 构建并部署本 Mod（`tools/build.ps1`），启动游戏读档。
2. 打开 `BepInEx/LogOutput.log`，收集以下前缀的日志：
   - `[HudStatusIconHost][probe]`：HUD 子对象树（3 层），用于定位原版“已装备工具图标行”。
   - `[SkillSignal][probe]`：技能 action 是否绑定成功，或列出可用成员。
   - `[StatusIcons]`：图标投影与驱动日志。
3. 打开 `BepInEx/config/CrestsEvolve/binding-report.json`，检查
   `player.health.get` / `player.maxhealth.get` 是否为 `resolved`。
4. 把上面的日志片段与 binding-report 结果贴回会话。

## 拿到数据后我会更新

- `UI.StatusIcons.RowAnchor`：填原版工具行对象路径（相对 BindOrbHudFrame）。
- `UI.StatusIcons.SkillActionCandidates`：填实际技能 action 名。
- `config/game-bindings.json` 与 `查证笔记.md`：记录 E1 验证结果。
- 若绑定失败，对应驱动保持禁用并只输出日志，不影响游戏启动。
