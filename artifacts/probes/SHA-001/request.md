# SHA-001 探针请求：奥术彗星灵火特效

日期：2026-08-11
目的：确认萨满奥术彗星的“蓝色灵火”视觉表现（已反编译定位 `HeroWispLantern.wispPrefab`）。

## 当前实现

- `SpiritFlameSpawner` 优先使用原版 `HeroWispLantern.wispPrefab`（灵灯 wisp，E1），
  在玩家位置生成并 1 秒后销毁；日志前缀 `[SpiritFlame]` / `[ShamanArcaneComet]`。

## 需要用户在游戏内执行

1. 装备萨满纹章 + Ionia，等先攻类 10 秒计时满后用技能命中敌人；
2. 收集 `[ShamanArcaneComet] skill hit consumed` 与 `[SpiritFlame] placeholder blue flame spawned` 日志；
3. 确认召唤出的灵火外观是否为蓝色 wisp/火焰；若 wisp 未找到或外观不符，
   用 CUEP 在玩家附近查找“蓝色灵火”对象，导出完整对象路径、prefab 名与组件；
4. 把日志与截图贴回，确认是否继续使用 `HeroWispLantern.wispPrefab` 还是换 `Effects.LifebloodHealEffect`。

## 拿到数据后我会更新

- `SpiritFlameSpawner`：改用真实 prefab/路径；
- `docs/03_功能整合.md`：`SHA-001` 状态升级；
- `查证笔记.md`：记录灵火资源证据。
