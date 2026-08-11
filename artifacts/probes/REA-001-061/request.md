# REA-001/REA-004~008 探针请求：电刑燃爆 / 从刃窗口与消耗

日期：2026-08-10
目的：把电刑燃爆投放、从刃火刀窗口与消耗、火刀视觉从“架构完成/待本机验证”升级为 E1 游戏内验证。

## 需要用户在游戏内执行

1. 构建并部署本 Mod（`tools/build.ps1`），启动游戏读档并装备收割者纹章 + Ionia。
2. 收集日志前缀：`[ReaperElectrocute]`、`[ReaperSubBlade]`、`[Explosion]`、`[Event] AttackStarted`、`[Event] Parried`、`[SkillSignal][probe]`。
3. 电刑验证：
   - 等 10s 基础 +1；模式 A 下普攻/法术各叠 1 层，满 3 后下一次普攻清空并在玩家周围燃爆；
   - 模式 B 下法术/普攻各叠 1 层，满 3 后下一次法术伤害清空并燃爆；
   - 确认 `binding-report.json` 中 `player.explosion.apply` 为 `resolved`，且敌人确实受到燃爆伤害。
4. 从刃验证：
   - 攻击挥出后 0.20–0.30s 按 cast 键 → +1 层；0.27–0.30s → +3 层；
   - 层数 >0 时普攻伤害提升（对比日志/飘字），3 层时拼刀/冲刺攻击/蓄力攻击清空并燃爆；
   - 观察普攻是否带火刀视觉（`HeroNailImbuement.SetElement`），以及火刀视觉是否会额外刷新正常火刀 Buff。
5. 若 `player.explosion.apply` / `player.tool.fire-imbue` 为 `not-found` 或 `ambiguous`，把 `binding-report.json` 与 `HealthManager`/`HeroNailImbuement` 候选成员清单贴回。

## 拿到数据后我会更新

- `config/game-bindings.json` 与 `查证笔记.md`：升级 E1 签名/字段；
- `PlayerExplosionSpawner`：按实际 `HitInstance` 默认值修正（如需要）；
- `ReaperSubBladeDriver`：按实际窗口与消耗表现修正；
- `docs/03`：`REA-001`/`REA-004~008`/`REA-061` 状态与验收记录。
