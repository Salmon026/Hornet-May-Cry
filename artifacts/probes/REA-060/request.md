# REA-060 探针请求：收割者强化状态 / 缚丝完成 / 丝球掉率与 FSM

日期：2026-08-10
目的：把强攻图标（`REA-060`）依赖的候选绑定从 E3/U 升级为 E1。

## 需要用户在游戏内执行

1. 构建并部署本 Mod（`tools/build.ps1`），启动游戏读档并装备收割者纹章。
2. 收集以下前缀日志：
   - `[ReaperState]`：`player.reaper.state.mode` 是否 resolved、访问器是否就绪；
   - `[ReaperStrong]`：进入强化、再次缚丝充能、普攻消耗、强化结束日志；
   - `[ReaperSilkDrop]` / `[ReaperSilkBundle]`：掉率补丁与 FSM 修改是否生效或失败；
   - `[Event] BindCompleted`：缚丝完成事件是否发布。
3. 游戏内动作：
   - 缚丝进入收割者强化 → 强攻图标出现并倒计时；
   - 强化中再次缚丝 → 图标回满、充能 3 次普攻；
   - 强化中普攻 3 次 → 攻速 +20%、丝球掉率 15/50/35，3 次后恢复；
   - 观察丝球自然消失与缚丝完成是否自动收集。
4. 打开 `BepInEx/config/CrestsEvolve/binding-report.json`，检查：
   - `player.reaper.state.mode` / `player.reaper.bind.completed` / `player.reaper.payout` / `player.reaper.bundle.probabilities` 是否 `resolved`；
   - 若 `not-found`/`ambiguous`，把报告与 `HeroController` 候选成员清单贴回。
5. 若出现 `[ReaperSilkBundle]` 警告，用 CUEP/FSM 工具导出 `Reaper Silk Bundle` 的 FSM 结构（FSM 名、状态、事件、Action 类型）。

## 拿到数据后我会更新

- `config/game-bindings.json` 与 `查证笔记.md`：升级为 E1 签名；
- `ReaperStateAccessor`：按实际成员名修正解析；
- `ReaperSilkBundleAutoCollect`：按实际 FSM 指纹修正；
- `docs/03_功能整合.md`：`REA-060` 状态与验收记录。
