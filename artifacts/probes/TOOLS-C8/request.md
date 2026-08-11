# 探针请求 TOOLS-C8：护佑钟（Bell Bind）命中伤害识别

- Feature IDs：C8 / 蓝黄工具 4 号（护佑钟 L2/L3：Bind 伤害 ×2/×3）
- 目标：确认护佑钟 Bind 造成的伤害是否经过 `HealthManager.Hit(HitInstance)`，以及 `HitInstance.RepresentingTool` 是否为 Bell Bind。
- 允许修改目录：`src/CrestsEvolve/GameInterop/Patches/`、`tests/`
- 本机游戏构建：`Assembly-CSharp.dll` SHA-256 `70713BB2...7114BB`（2026-08-11）
- 已有 E1：`WillDoBellBindHit()`、`bellBindFSM`（“Is Shielding”变量）；命中链路无证据（U）

## 需要采集

1. 装备 Bell Bind 并完成一次 Bind 命中，在 `HealthManager.Hit(HitInstance)` 前缀打印完整 HitInstance。
2. 记录该次命中的 `RepresentingTool`（null / Bell Bind / 其他）与 `Source` 对象路径、名称。
3. 若 `RepresentingTool` 为 null，导出负责 Bind 伤害的 FSM/动作链（对象路径、FSM 名、状态名、Action 类型、命中的目标生成器），确认伤害来自哪个对象。
4. 分别测 L2（×2）与 L3（×3）各一次，记录最终伤害数字与命中对象名。

## 拿到证据后的动作

- 若命中带 `RepresentingTool=Bell Bind`：中心路径已覆盖，移除 `BellBindHitPrefix` 的 Source 名兜底，收紧为精确识别。
- 若只有对象名可识别：保留当前 `IsBellBindSource` 启发式并升级为 E1；若连对象名都不稳定，则禁用该倍率并记录。
