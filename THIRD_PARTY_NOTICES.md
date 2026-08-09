# Third-party notices checklist

发布前为实际使用的每一项填写版本、许可证、链接、用途、是否修改及是否随包分发：

- BepInEx
- Harmony/HarmonyX
- Needleforge
- Silksong.FsmUtil
- Silksong.PrepatcherPlugin
- Silksong.UnityHelper
- 任何复制或修改过代码的参考 Mod

原版游戏资源只从玩家本机运行时加载，不放入发布包。

## 已接入项（2026-08-08）

| 项目 | 版本 | 许可证 | 用途 | 是否修改 | 随包分发 |
|---|---|---|---|---|---|
| Needleforge | 0.9.0 | GPL-3.0 | 自定义纹章/工具/动作集 API（运行时插件，游戏内已安装） | 否 | 不随包分发，作为依赖安装 |
| Silksong.FsmUtil | 0.3.17 | EUPL-1.2 | Needleforge 依赖，FSM 编辑库 | 否 | 不随包分发，作为依赖安装 |
| Silksong.PrepatcherPlugin | 1.4.0 | EUPL-1.2 | Needleforge 依赖，PlayerData 投影 | 否 | 不随包分发，作为依赖安装 |

注意：编译期直接引用 GPL-3.0 的 Needleforge.dll 可能使本项目承担 GPL-3.0 义务；发布前需由开发者确认许可证策略（例如本项目整体采用 GPL-3.0，或改为运行时反射调用并重新评估）。

## 参考 Mod 复用状态（2026-08-08）

| 参考项目 | 许可证 | 复用方式 |
|---|---|---|
| Silksong.CrestOptimizer | MIT（Copyright 2025 DanielStegink） | 已复制其“F1 配置数值表”结构思路到 `Core/Balance` 与 `Features/BalanceBinder`，保留版权声明 |
| Silksong.BetterReaper | MIT（Copyright 2025 Clazex） | 仅提炼收割者数值线索到 `docs/02`，尚未复制代码 |
| Needleforge / GamblerCrest / Silksong-Mods | GPL-3.0 | 未复制代码；仓库未转 GPL-3.0 前只提炼行为 |
| BetterBeastCrest / NeedleArts / ReplenishTools / ShamanBindBuff | 无许可证 | 不复制，只提炼行为清单 |
| Truinto-Silksong | MIT NON-AI | 不复制（含 AI 训练限制条款），只提炼行为 |
| ItemChanger.Silksong | LGPL | 未使用；若后续作为库依赖引入需保留 LGPL 声明 |

### MIT 版权声明

本仓库的数值中心结构参考自以下 MIT 项目（许可证全文见 `工具/` 对应目录）：

- Silksong.CrestOptimizer — Copyright (c) 2025 DanielStegink
- Silksong.BetterReaper — Copyright (c) 2025 Clazex
