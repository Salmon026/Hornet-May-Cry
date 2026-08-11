# 探针请求 TOOLS-C2：撬赃钩（Thief Claw）第三段命中识别

- Feature IDs：C2 / 蓝黄工具 16 号（撬赃钩 L2/L3）
- 目标：确认 Clawline 三段命中中“第三段（终结段）”的运行期可识别特征，用于把 ×2/×4 只作用于第三段。
- 允许修改目录：`src/CrestsEvolve/GameInterop/Patches/`、`tests/`
- 本机游戏构建：`Assembly-CSharp.dll` SHA-256 `70713BB2...7114BB`（2026-08-11）
- 已有 E1：`HitInstance.RepresentingTool`、`HeroController.cState.whipLashing`；第三段标识无证据（U）

## 需要采集

1. 使用 UnityExplorer / CUEP 或运行日志，装备 Thief Claw 后依次执行 Clawline 三段命中。
2. 对每一段命中输出 `HealthManager.Hit(HitInstance)` 进入时的完整字段：`RepresentingTool`、`Source` 对象路径/名称、`AttackType`、`DamageScalingLevel`、`IsHarpoon` 等。
3. 若 HitInstance 没有可区分字段，改为导出 `Hero_Hornet` 上 Clawline 相关 FSM 的状态序列（对象路径、FSM 名、状态名、进入事件），确认第三段对应哪个状态/事件。
4. 记录第三段命中的 `Source` 对象名与实例 ID；与第一/二段对比。

## 拿到证据后的动作

- 若找到稳定标识：实现 `ThiefClawThirdHitPrefix`（仅第三段乘 `ClawlineDamageMultiplier`），更新 `game-key-registry.json` 为 E1。
- 若没有稳定标识：保持 C2 现状（通用路径不乘），把 `ClawlineDamageMultiplier` 标记为待接线。
