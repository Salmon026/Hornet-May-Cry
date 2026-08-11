# 记忆晶石（Revenge Crystal）FSM 与触发链路记录

日期：2026-08-12
证据来源：`artifacts/probes/HEALTH-001/fsm-dump/`（FsmDump 静态导出，命令见该目录 README；bundle：`coremanagers_assets__gamecameras.bundle` + `localpoolprefabs_assets_shared.bundle`）。

## 1. 当前 Mod 触发链路（0.53.0 / 0.54.0）

| 场景 | 触发入口 | 生成数量 |
|---|---|---|
| 原版 L1（受击） | 原版未知挂载点生成 1 个冰像（本 Mod 不接管） | 1 |
| L2 / L3（普通槽受击） | `BlueToolEffectPatches.RevengeCrystalTakeDamagePrefix/Postfix`：`health + healthBlue` 前后差判定实际掉血，普通槽 + 有效等级≥2 时补足 | L2 共 2（补 1）、L3 共 3（补 2） |
| 白槽（Bind 回血） | `RevengeCrystalWhiteSlotDriver.OnHealResolved`：白槽 + `RevengeWhiteOnHeal` + `HealSourceKind.Bind` + `Applied>0` | 1 |

统一生成器：`RevengeCrystalSpawner.Spawn(count)`。

解析顺序：
1. Addressables 反射加载 `Assets/Prefabs/Heroes/Tools/Revenge Crystal Hornet.prefab`（E1：bundle 容器路径）；旧名字 `Revenge Crystal Hornet` 只作兼容候选，且必须通过 FSM 特征校验。
2. 失败后直接 `AssetBundle.LoadFromFile` 读 `localpoolprefabs_assets_shared.bundle` 并 `LoadAsset<GameObject>(PrefabPath)`。
3. 再失败按唯一运行时对象名定位（多匹配视为歧义并禁用）。
4. 生成走 `ObjectPoolExtensions.Spawn`（保证 `RecycleSelf` 可回收）；生成后强制 `SetActive(true)`、把 FSM 重置到 `Init Wait`，并绑定 `Hero` GameObject 变量，避免池化实例停在 Recycle 状态导致“生成成功但不可见”。

额外：`SpawnQueueGroup` 的 `AddSpawned` 会在队列数量达到 `groupLimit` 时把最早对象发 `SPAWN DEQUEUED` 挤爆；`Revenge Crystal Hornet` 组上限很可能为 1。为了让多次受击/回血的冰像共存，`RevengeCrystalSpawner` 首次生成前会把该组 `groupLimit` 反射抬到 16。

0.58.3：白槽改为“完整 Bind 即触发”（`Requested>0`，多重缚丝每段 1 个）；L2/L3 受击由 `RevengeCrystalClonePatch` 在原版第一个冰雕入队后下一帧复制 `count-1` 个（`RevengeCrystalCloneMarker` 防递归，`RevengeCrystalCloneOffsetter` 分散位置）。

0.58.4：冰雕共存上限改为 3；克隆方案已移除，L2/L3 受击改回 `RevengeCrystalSpawner.Spawn(extras)`（与白槽同一生成路径）。

注意：`Revenge Crystal Hornet` 这个名字同时是 `spawnqueuegroups.bundle` 的 Spawn Queue Group 资产，按名字加载可能拿错对象；当前生成器用 `LooksLikeStatuePrefab`（FSM 名 `FSM` + `Form Antic Pt`/`Enemy Damager` 变量）校验。

## 2. FSM 1：Revenge Crystal Hornet（冰像本体）

原始 dump：`artifacts/probes/HEALTH-001/fsm-dump/output/sections2/25_Revenge Crystal Hornet  version_2  startState_Init Wait__FSM.txt`

### 事件

`DISABLE`、`FINISHED`、`ATTACK`、`CLEAR EFFECTS`（global）、`NAIL HIT`、`SPAWN DEQUEUED`

全局转换：`[CLEAR EFFECTS] -> Recycle`

### 变量

| 类型 | 名称 | 初值/引用 |
|---|---|---|
| float | Rotation | 0 |
| int | Num | 0 |
| int | Active Count | 0 |
| string | Anim | 空 |
| gameObject | Form Antic Pt | `Pt ReformAntic`（localpoolprefabs_assets_shared.bundle:496073675774271378） |
| gameObject | Form Pt | `Pt Form`（2453053361433452434） |
| gameObject | Idle Pt | `Pt Idle`（2265934142971092882） |
| gameObject | Enemy Damager | `Enemy Damager`（5594805510154133394） |
| object | Alert Range | `AlertRange`（-8431291190748995694） |

### 状态机

`Init Wait → Appear Antic 1 → Appear Antic 2 → Appear Begin → Appear → Idle → Burst Antic → Crystal Burst → Spike Break → Recycle`

关键行为：
- Init Wait：隐藏 Mesh/Collider/Enemy Damager，下一帧开始出现。
- Appear Antic 1：`AddSpawnedToQueueGroup` 加入 `spawnqueuegroups.bundle` 组 PPtr `-4152969011504091877`；随机 Z 旋转 -30~30；0.1s 后贴 Hero 位置。
- Appear：随机 1~4 选 `Appear {n}` 动画，播放 Form 粒子。
- Idle：开 Collider、播放 Idle 粒子；`CheckAlertRange`（敌人进范围 0.1s 后发 `ATTACK`）；8s 后进 Auto Break Wait。
- Auto Break Wait：抖动 + `CheckAlertRange`，1s 后自动 Burst Antic。
- Burst Antic：按 `Num` 播 `Break {n}` 动画。
- Crystal Burst：隐藏 Mesh、播放 Form 粒子、径向生成 **8 个** `Revenge Crystal Spikes`（半径 4、360°、角度误差 ±2）、开 Enemy Damager、震屏。
- Spike Break：播破碎音效、关 Enemy Damager。
- Recycle：`RecycleSelf`。

触发爆炸的事件：`ATTACK`（敌人进入 Alert Range）、`NAIL HIT`（被 Hornet 攻击命中）、`SPAWN DEQUEUED`（生成队列出队）、`FINISHED`（8s + 1s 自动破碎）。

## 3. FSM 2：Revenge Crystal Spikes（冰像爆炸尖刺）

原始 dump：`artifacts/probes/HEALTH-001/fsm-dump/output/sections2/26_Revenge Crystal Spikes  version_2  startState_Init__Control.txt`

### 事件

`FINISHED`、`BREAK`、`FIRE`、`SPIKES BREAK`、`SPIKES JITTER`

### 变量

| 类型 | 名称 | 初值/引用 |
|---|---|---|
| float | Rotation | 0 |
| gameObject | Pt Shatter | `Pt Shatter`（3813801524470131253） |
| gameObject | Self | null |
| gameObject | Sprite | `Sprite`（-7477992687447791051） |
| gameObject | Spawn Terrain Detector | `Spawn Terrain Detector`（-6659262401445844427） |

### 状态机

`Init → Active → Break → Recycle`

关键行为：
- Init：设 Kinematic、显示 Sprite、播 `Spike Form`。
- Active：开 Terrain Detector；Trigger2dEvent 命中地形发 `BREAK`；动画结束发 `FINISHED`。
- Break：隐藏 Sprite、播 Shatter 粒子、等待粒子（3s 超时）。
- Recycle：`RecycleSelf`。

## 4. 已确认与未确认

| 项 | 状态 |
|---|---|
| 冰像/尖刺 FSM 状态、事件、变量、动作 | E1（FSM dump 完整导出） |
| `Revenge Crystal Hornet` 资产名与 prefab 路径 | E1（FSM dump + bundle 容器路径 `Assets/Prefabs/Heroes/Tools/Revenge Crystal Hornet.prefab`） |
| 原版受击生成冰像的外部 Spawn 挂载点 | U（现有 dump 中只有冰像自身 `AddSpawnedToQueueGroup` 与 `SPAWN DEQUEUED`，未找到谁向该队列入队/出队） |
| `SpawnQueueGroup.groupLimit` | 原版默认很可能是 1；Mod 运行时抬到 16 以支持多次触发的多冰像共存（待本机日志确认） |
| Addressables 地址 key | U（prefab 路径已确认，Addressables key 仍待运行日志确认；另有 AssetBundle 兜底） |
| L2/L3 / 白槽补足触发 | E0（当前仓库代码）+ 待本机验证 |

## 5. 相关仓库文件

- `src/CrestsEvolve/GameInterop/RevengeCrystalSpawner.cs`
- `src/CrestsEvolve/Features/Tools/Blue/RevengeCrystalWhiteSlotDriver.cs`
- `src/CrestsEvolve/Features/Tools/Blue/RevengeCrystalRules.cs`
- `src/CrestsEvolve/Features/Tools/Blue/RevengeCrystalTool.cs`
- `src/CrestsEvolve/GameInterop/Patches/BlueToolEffectPatches.cs`（RevengeCrystalTakeDamage*）
- `src/CrestsEvolve/Bootstrap/ModBootstrap.cs`（Spawner/WhiteDriver 装配）
