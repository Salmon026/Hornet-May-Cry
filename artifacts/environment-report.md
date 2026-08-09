# 环境冻结报告（Phase 0）

生成时间：2026-08-08
目标：为《空洞骑士：丝之歌》CrestsEvolve 模组建立本机证据基线。所有游戏 Key/绑定结论以此报告为准，报告中未验证项不得写入正式绑定。

## 1. 游戏

| 项 | 值 |
|---|---|
| Steam 名称 | Hollow Knight: Silksong |
| Steam AppID | 1030300 |
| 安装目录 | `C:\Program Files (x86)\Steam\steamapps\common\Hollow Knight Silksong` |
| Steam BuildID | 22479045（appmanifest_1030300.acf） |
| 最近更新 / 最近游玩 | 2026-03-25 / 2026-03-04（时间戳 1774446582 / 1772642821） |
| 可执行文件 | `Hollow Knight Silksong.exe`（PE machine 0x8664 = x64） |
| 运行模式 | Mono（存在 `Hollow Knight Silksong_Data\Managed` 与 `MonoBleedingEdge`） |
| Unity 版本 | 6000.0.50f1（globalgamemanagers 元数据） |
| 操作系统 | Windows 10.0.26200（64 位） |

## 2. 框架与前置

| 项 | 值 |
|---|---|
| BepInEx | 5.4.23.4（`BepInEx\core\BepInEx.dll`） |
| Harmony | BepInEx core 自带 `0Harmony.dll` / `0Harmony20.dll` / `HarmonyXInterop.dll`；插件侧使用 NuGet HarmonyX 2.9.0 |
| Needleforge | **0.8.1**（本机实际；skill 基线记录 0.9.0，与本机不一致，以本机为准；csproj 引用保持注释未启用） |
| CUEP | shownyoung-CUEP-0.5.2（UEP.dll 0.5.2.0） |
| Cinematic Unity Explorer | Yukikaco 1.3.5（UniverseLib 1.5.5） |
| ConfigurationManager | 18.3.0.0 |

## 3. 已安装插件

完整清单见 `artifacts/environment/plugins-list.txt`。要点：

- CrestsEvolve（本项目，2026-08-08 部署，尚未运行过）
- QueenCrest 0.1.4 + SkliMother EvolvedHealthBar V1.3
- 翻译前置 Silksong.I18N 1.0.2.0、游戏中随时改语言 1.4.0.0
- mod学习、两倍念珠、回到长椅 1.0.6.0、蜘蛛形态扫荡攻击 0.1.0.0
- Skip Intro 0.1.0、Insects May Cry、CustomNeedolin 0.2.0、全能增强模组

## 4. 游戏程序集

- `Hollow Knight Silksong_Data\Managed`：152 个 DLL（完整清单 `artifacts/environment/managed-assemblies.txt`）
- `Assembly-CSharp.dll`：7,004,160 字节；SHA-256 `70713BB2B1F1B0C4C6B7007FA6A8446CF79818CB5E308C48C094C4D1DE7114BB`
- 本机元数据已确认：纹章静态入口类为 `GlobalSettings.Gameplay`；`HeroController`、`ToolItemManager`、`ToolCrest`、`PlayerData`、`InputHandler` 均存在于全局命名空间（本项目已在此引用下编译通过）。

## 5. 日志基线

- `BepInEx\LogOutput.log`：最后写入 2026-03-05 00:46（旧日志，本项目插件尚未运行）；尾部快照见 `artifacts/environment/logoutput.tail.txt`
- 基线错误（来自其他 mod，与本项目无关）：`HeroController.get_IsSprintMasterActive` / `RunEffects.Update` 的 NullReferenceException
- 玩家日志：`%USERPROFILE%\AppData\LocalLow\Team Cherry\Hollow Knight Silksong\Player.log`（254,925 B）与 `Player-prev.log`（346,386 B）
- `BepInEx.cfg` 副本：`artifacts/environment/BepInEx.cfg`

## 6. 存档

- 位置：`%USERPROFILE%\AppData\LocalLow\Team Cherry\Hollow Knight Silksong\`
- 槽位目录：`1015896576`（46 个文件，约 17.8 MB）
- 备份：`C:\Users\KiM\Documents\SilksongSaveBackups\slot-1015896576-20260808-140206\`（含 AppConfig.ini；不入库）
- 独立测试存档：**待办**（需启动游戏后新建，并在此记录路径）

## 7. Phase 0 验收与待办

已完成：

- [x] 记录游戏/平台/Unity/BepInEx/前置版本
- [x] 导出插件清单、Managed 程序集清单、BepInEx.cfg、日志快照
- [x] 备份现有存档

待用户配合完成（需要启动游戏）：

- [ ] 无 Mod 冷启动一次，确认日志无红色加载错误
- [ ] 仅框架 + 探针插件启动验证
- [ ] CUEP / UnityExplorer 实际查看 `HeroController`、PlayMakerFSM、SpriteRenderer、tk2d 组件
- [ ] 新建独立测试存档并记录路径
- [ ] 运行 CrestsEvolve，生成 `binding-report.json`（Phase 1）

## 8. 结论

本机环境为 Mono / Unity 6000.0.50f1 / BepInEx 5.4.23.4；Needleforge 本机 0.8.1 与 skill 基线不同，后续引用以本机为准。工程已能在引用真实 `Assembly-CSharp.dll` 下编译并部署，尚未进行任何游戏内运行验证。

## 9. 2026-08-08 清理记录（Phase 1 准备）

- 首次启动发现：本项目插件因版本号 `0.1.0-architecture` 不合法被 BepInEx 跳过（已改为 `0.1.0` 并重新部署）；旧版 Crest Key + Directions V5（Insects May Cry 目录）等第三方 mod 与本项目逻辑冲突；Needleforge 0.8.1 缺少依赖 `Silksong.FsmUtil`（日志报 FileNotFoundException）。
- 已把 14 个第三方 mod 移动到 `C:\Program Files (x86)\Steam\steamapps\common\Hollow Knight Silksong\BepInEx\plugins_backup-20260808-140701\`，包括：Skip Intro、CinematicUnityExplorer（旧）、CustomNeedolin、Insects May Cry、Needleforge 0.8.1、QueenCrest、全能增强模组、mod学习.dll、两倍念珠.dll、回到长椅.dll、游戏中随时改语言.dll、翻译前置 Silksong.I18N.dll、蜘蛛形态扫荡攻击 ScuttleAttacks.dll。
- 保留：CrestsEvolve（本项目）、shownyoung-CUEP-0.5.2、Yukikaco-Cinematic Unity Explorer 1.3.5、mod 配置管理器 18.3。
- 待办：重新启动游戏，验证 CrestsEvolve 正常加载、无红色错误、生成 `BepInEx\config\CrestsEvolve\binding-report.json`。
