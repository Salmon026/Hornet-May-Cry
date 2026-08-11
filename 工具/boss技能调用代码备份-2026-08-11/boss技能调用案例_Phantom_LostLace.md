# 案例研究：Phantom（幽影）与 Lost Lace（失落蕾丝）技能调用方案

> 日期：2026-08-10
> 游戏：Hollow Knight: Silksong（Steam AppID 1030300）
> 目的：研究两个 boss 技能在游戏内的 **key 与机制**（动画 clip、FSM 状态/事件、攻击判定对象、特效对象），为「玩家角色释放同款技能」的 mod 提供可直接落地的调用清单。**不含美术素材导出。**
> 证据等级：E1（本机 bundle 离线解析，UnityPy + typetree）；关键 API 另经 ilspycmd 反编译 `Assembly-CSharp.dll` / `PlayMaker.dll` / `TeamCherry.TK2D.dll` 交叉确认。

---

## 0. 一句话结论

**boss 每个技能 = 四要素**：`Tk2dPlayAnimation(clipName)` 动画 + `ActivateGameObject(攻击对象)` 判定 + 运动/朝向 action + 事件链（动画完成 → NEXT/FINISHED → 下一状态）。攻击对象是场景 GameObject，挂 `PolygonCollider2D + .DamageHero`（对玩家伤害）组件。玩家要释放 boss 技能，只需：**把动画 clip 注入玩家动画库 + 用玩家攻击系统（或实例化攻击对象）产生判定 + 播放对应特效**。

---

## 1. 通用机制（两个 boss 一致）

### 1.1 技能状态链模板（以 Phantom Stab 1 为例，完整参数）

```
STATE 'Stab 1'
  --(FINISHED)--> Stab 2
  [action] Tk2dPlayAnimationWithEvents   clipName='Stab 1'          ← 动画 key
  [action] ActivateGameObject            gameObject='var:Hit Stab 1' ← 攻击判定对象 key
  [action] SetVelocityByScale / DecelerateXY                          ← 运动
  [action] AudioPlayerOneShotSingle                                  ← 音效
```

### 1.2 攻击判定对象结构（已拆解确认）

```
GameObject 'Hit Stab 1' / 'Charge Hit' / 'Lost_Lace_Cross_Slash'
├─ Transform
├─ PolygonCollider2D          ← 判定范围（接触玩家触发）
└─ MonoBehaviour .DamageHero  ← 对玩家造成伤害的组件
   └─（可选）PlayMakerFSM + PlayMakerCollisionEnter2D（如 Charge Hit 的命中逻辑）
```

### 1.3 关键 API（反编译确认）

| 层 | API |
|---|---|
| 动画 | `tk2dSpriteAnimator.Library.clips`（可读写）、`Library.GetClipByName(name)`、`Play(name)`、`PlayFromFrame`；`Tk2dPlayAnimationWithEvents` 的 `clipName`/`animationCompleteEvent` 参数 |
| FSM | `PlayMakerFSM.Fsm` → `GetState(name)` / `SetState(name)` / `ActiveStateName` / `Variables.GetFsmFloat(name)`；`SendEventToFsmOnGameObject(go, fsmName, event)` |
| 伤害 | `HealthManager.Hit(HitInstance)`、`DamageEnemies.DoDamage`（玩家攻击侧）；boss 攻击侧 = `DamageHero` 组件 |
| 程序集 | 动画 `TeamCherry.TK2D.dll`；FSM `PlayMaker.dll`（`HutongGames.PlayMaker` 命名空间） |

---

## 2. 案例一：Phantom（幽影）

### 2.1 定位

| 项 | 值 |
|---|---|
| 场景 bundle | `scenes_scenes_scenes/organ_01.bundle` |
| Boss GameObject | `Phantom`（另有 `DC Phantom`、`Organ Phantom`、`Fog Follow Phantom`、`phantom_parry_blade`） |
| 主 FSM | `Phantom` → **Control**（147 状态 / 40 事件，start=`Pause`） |
| 辅助 FSM | `Stun Control`（17）、`Death Control`（4）、`Fog Follow Phantom` / `Fog Follow Hornet` |
| 事件集（关键） | FINISHED / ATTACK / NEXT / LAND / STUN / TOOK DAMAGE / MULTI HIT CONNECT / TO P2 / TO P3 |

### 2.2 技能清单（状态链 → 动画 key → 攻击/特效对象 key）

| 技能 | 状态链（→为事件转移） | 动画 clip key | 攻击对象 / 特效对象 |
|---|---|---|---|
| **Stab 刺击连段**（核心） | `Stab Antic → Stab 1→2→3→4→5→6`（FINISHED 链）→ `Stab Check` | `Stab Antic`、`Stab 1`、`Stab 2`、`Stab 3`、`Stab Recover`、`StabToEvade` | `Hit Stab 1`、`Hit Stab 2`、`Catch Hit Stab` |
| **Parry 格挡反击**（招牌机制） | `Parry Antic → Counter Stance`（等待被击）→ `Parry Block` / `Parry Stab` / `Parry Miss` / `Parry End` | `Parry Antic`、`Parry Stance`、`Parry Hit`、`Parry Clash`、`Parry Stab`、`Parry Stab FollowThru`、`Parry StabMiss`、`Parry End`、`Parry Absent` | `Hit ParryStab`、`Parry Clash Effect`、`Parry SlashLine`、`Parry Swipe`、`Counter Flash` |
| **G Throw 地面投矛** | `G Throw Antic → G Throw → G Dash → G Pull Antic → G Pull Wait → G Thunk` | `Throw Antic`、`Throw`、`Throw Dash`、`Throw Pull`、`Pin Fly`、`Pin Thunk` | `Pin Projectile`、`Pin Thunk`、`Pin Grab Effect`、`Throw Effect` |
| **A Throw 空中投矛** | `Set A Throw → A Throw Antic → A Throw → Flip? → A Dash → A Catch → A Fall` | `Air Throw Antic`、`Air Throw`、`Air Throw Dash`、`Air Throw Pull`、`A Throw Grab` | 同上（空中变体） |
| **Dragoon 突刺冲锋** | `Dragoon Antic → Dragoon Launch → Dragoon Away → Dragoon Down → Dragoon Blast → Dragoon End`（+ `Dragoon Rage` / `Quick Dragoon`） | `Dragoon Antic`、`Dragoon Antic Q`、`Dragoon Up`、`Dragoon Down`、`Dragoon Land` | `Dragoon Blast`、`Dragoon Down`、`Dragoon Focus` |
| **Cross Slash 终段交叉斩** | `Cross Slash → Final Catch → Final Catch 2 → Clash Cutscene → Kickback → DC Prepare → DC Dash → Time Freeze → Cross Slash End` | `DC Hornet Prepare`、`DC Hornet Dash`、`DC Hornet Land`、`DC Hornet End`、`DC Land`、`DC Prepare`、`Final Parry Dash`、`Final Parry Hit` | `DC Phantom`、`DC Hornet`、`Hero Clash Effect`、`Death Mask` |
| **Fog 迷雾**（阶段机制） | `Fog In` / `Fog In 2` / `Final Fog` | `Tele In`、`Tele Out` | `Final Fog`、`Phantom_Light` |
| **死亡演出** | `Blood Stream → Death Steam → Death Explode → End Recover → Raise Phantom` | `Dead`、`Death Stagger`、`Rage Roar` | `Blood Stream`、`Blood Stream 2`、`Death Pin` |
| 其他 | `Evade`（Evade Antic→Evade→Evade Land）、`Jump`（Jump Antic→Aim Jump→Jump→In Air→Land）、`Sing` | `Evade`/`Evade Antic`/`Evade Recover`、`Jump`/`Jump Antic`/`Jump Fall`/`Land`、`Organ Playing`、`Idle`/`Run` | `Dash Effect` |

### 2.3 机制要点

- **格挡是 Phantom 的灵魂**：`Counter Stance` 状态里 boss 处于可弹反姿态，玩家攻击触发 `Parry Block`/`Parry Stab`；`Hit ParryStab` 是弹反后的反击判定对象。
- 阶段：`Set Arena`/`Phase Antic`/`Phase In`/`Final Phase?` 驱动 1/2/3 阶段（雾越来越浓）。

---

## 3. 案例二：Lost Lace（失落蕾丝，第三章最终 boss）

### 3.1 定位

| 项 | 值 |
|---|---|
| 场景 bundle | `scenes_scenes_scenes/abyss_cocoon.bundle` |
| Boss GameObject | `Lost Lace Boss`（另有 `Lace Body`、`Lace Dummy`、`LaceLight`、`lace_abyss_npc`） |
| 主 FSM | `Lost Lace Boss` → **Control**（206 状态 / 50 事件，start=`Pause`） |
| 子技能 FSM | `Summon Bullets`（12）、`Circle Slash Catch`（5，接刃）、`Tendril Cooldown`、`Stun Control`（17）、`Death Control`（11） |
| 事件集（关键） | FINISHED / ATTACK / CROSS SLASH / COUNTER / J SLASH / TENDRIL / VOMIT / BULLET SUMMON / ABYSS WAVE / TO P2 / TO P3 / TO P4 / MULTI HIT CONNECT / HERO COLLIDE |

### 3.2 技能清单

| 技能 | 状态链 | 动画 clip key | 攻击对象 / 特效对象 |
|---|---|---|---|
| **Combo Slash 连斩** | `ComboSlash 1→2→3→4→5→6→7` → `Combo Strike 1→2→Finisher` | `Combo Slash Triple`、`MultiHit Slash`、`MultiHit Slash Air`、`Quick Slash`、`Rising Slash Multi` | `Combo Slash 1`、`Combo Slash 2`、`Combo Slash BodyCatcher`、`MultiHit`、`MultiHit Air`、`Circle Slash Mutli` |
| **Charge 蓄力突进** | `Charge Antic → Charge → Charge Recover`（可被 `Charge Break`） | `Charge Antic`、`Charge`、`Charge Recover`、`Charge Crossup`、`Charge Strike` | `Charge Hit`（含独立 FSM + CollisionEnter2D）、`ChargeMulti Hit` |
| **Downstab 下刺** | `Downstab Antic → Downstab → Downstab Land` | `Downstab`、`Downstab Antic Q`、`Downstab End`、`Downstab Followup`、`Downstab Strike` | `Downstab Hit` |
| **Counter 格挡反击** | `Counter Antic → Counter Stance → Counter End / Counter Hit`（+ `Counter Type`/`Counter TeleOut`/`Counter TeleIn`） | `Counter Stance`、`Counter Hit`、`Counter End`、`Counter Antic Fast` | `Counter Flash`、`Parry Clash Effect` |
| **RapidSlash 快速斩** | `RapidSlash Charge → RapidSlash Loop → RapidSlash End`（+空中 `RapidSlashAir`） | `RapidSlash Charge`、`RapidSlash Loop`、`RapidSlash End`、`RapidSlashAir`、`RapidSlashAir End`、`RapidSlashAir End Q`、`RapidSlashAir TeleIn` | `RapidSlash Effect` |
| **J Slash 跳斩** | `J Slash M Antic → J Slash Multi → J Slash Multihit → J Slash Strike` | `Rising Slash Multi` | `MultiHit Air` |
| **Tendril 触须** | 地面：`Tendril G Antic → G Dash → G Whip → G Whip End`；空中：`Tendril A Antic → A Whip → A End`；召唤：`Summon Antic → Summon Thwip → Summon Tendril → Summon Loop` | `Tendril Whip A`、`Tendril Whip End A`、`Tendril Whip G`、`Tendril Whip End G`、`Tendril Summon` | `Whip Attack A`、`Whip Attack G`（+ `Lost_Lace_Black_Thread_Appear_Set` 系列） |
| **Vomit 吐丝喷射** | `Vomit Antic → Vomit Start → Vomit Fire → Vomit End → Vomit Cooldown`（地面/空中变体） | `Fireball Cast A`、`Fireball Cast G` | `Vomit Antic Effect`、`Vomit Spit Effect` |
| **Bullets 召唤子弹** | 主 FSM 发 `BULLET SUMMON` → 子 FSM `Summon Bullets`（12 状态） | `Cast Roar`、`Cast Roar End` | `Bullet S Ground 1`、`Bullet S Air`、`Bullet S Ground 2`、`Bullet S Air 2` |
| **Abyss Wave 深渊波** | `Set Abyss Wave → Wave Ptn → Wave L / Wave R → Abyss Return` | `Wall Bounce` | `Abyss Wave L1`、`Abyss Wave R1`、`Wave Antic L`、`Wave Antic R` |
| **Cross Slash 交叉斩（终段）** | `Thread Roar Antic → Thread Roar → CS Tele → CS Ready → Do CrossSlash → CS Slam → CS Flip Back`；接刃逻辑在子 FSM `Circle Slash Catch` | `CrossSlash Antic`、`Tele Out CS` | `Lost_Lace_Cross_Slash`、`lost_lace_cross_slash_catcher`、`Cross Slash Splash`、`Circle Slash Mutli` |
| **Stomp/Slam 践踏** | `Stomp Antic → Stomp → Slam` | `Stomp`、`Stomp Antic`、`Stomp End` | `Slam Tendrils` |
| **Sing 丝歌** | `Sing Antic → Sing → Sing End`（事件 `SING DURATION END`） | `Sing`、`Sing End` | — |
| 阶段系统 | `P2 Shift 1/2`、`P3 Dive Out / Roar / Start`、`P4 Shift 1/2` | `Mid Battle Roar`、`Refight Roar`、`Laugh`、`Stun Dive` | `Mid_Fight_Cocoon_break`、`Mid_Fight_Lace_reappear_antic` |

### 3.3 机制要点

- **交叉斩的接刃（Catcher）**：`Do CrossSlash` 状态用 `SetPositionToObject2D(gameObject='var:Lost_Lace_Cross_Slash', targetObject='var:Hero')` + `MatchScaleSign` 把攻击对象**瞬移到玩家位置**再激活；`lost_lace_cross_slash_catcher` 是玩家接刃判定（对应 `Circle Slash Catch` FSM，事件 `CATCH HERO`/`MULTICIRCLE START/STOP`）。
- 触须/子弹/深渊波都由主 FSM 发事件（`TENDRIL SUMMON`、`BULLET SUMMON`、`ABYSS WAVE`）驱动独立子 FSM。

---

## 4. 玩家调用方案（让 Hornet 释放 boss 技能）

### 4.1 机制四要素 → 玩家侧映射

| Boss 侧要素 | 玩家侧实现 |
|---|---|
| 动画 `Tk2dPlayAnimation(clipName)` | 把 boss 动画库的 clip **深拷贝进玩家动画库**：`new tk2dSpriteAnimationClip(src)` 或 `src.CopyFrom`，追加到 `HeroController.instance.AnimCtrl.animator.Library.clips`，**重建 lookup**（BetterBeastCrest `AnimationUtils.ReloadAnimationLookup` 模式）后 `animator.Play("Stab 1")` |
| 攻击判定 `ActivateGameObject(Hit Stab 1)` | 两条路：① 复用玩家攻击系统 `DamageEnemies`/`HealthManager.Hit(HitInstance)`（已有 WandererPassiveBridge/ReaperFireBladeBridge 先例）；② 从对应场景 prefab 实例化攻击对象（其 `DamageHero` 组件会打玩家——**需改伤害方向**，优先选①） |
| 特效对象（`Dash Effect`、`Counter Flash`、`Vomit Spit Effect` 等） | 从 `localpoolprefabs_assets` / 场景 Addressables 加载实例化（或直接用玩家已有的特效系统） |
| 事件链（`NEXT`/`FINISHED`） | 玩家侧用 `tk2dSpriteAnimator.AnimationCompleted` 事件驱动状态推进（等价于 Tk2dPlayAnimationWithEvents 的 `animationCompleteEvent`） |

### 4.2 落地代码骨架（BepInEx + Harmony）

```csharp
// 1) 注入动画（HeroController.Awake Postfix，参考 NeedleArts CopyAnims）
var heroLib = HeroController.instance.AnimCtrl.animator.Library;
foreach (var (bossClipName, newName) in new[] { ("Stab 1", "HeroStab1"), ("Parry Stab", "HeroParryStab") }) {
    var src = bossAnimLib.GetClipByName(bossClipName);          // boss 动画库（从 Phantom 场景对象取）
    if (src == null || heroLib.GetClipByName(newName) != null) continue;
    var copy = new tk2dSpriteAnimationClip(src) { name = newName };
    heroLib.clips = heroLib.clips.Append(copy).ToArray();
}
AnimationUtils.ReloadAnimationLookup(heroLib);                 // 反射重置 lookup + ValidateLookup()

// 2) 释放技能（输入触发）
heroAnim.Play("HeroStab1");                                    // 播放 boss 动画
heroAnim.AnimationCompleted += (a, c) => {
    // 动画播完 → 攻击判定：复用玩家攻击（DamageEnemies），带 boss 数值
    // 参考已有 WandererPassiveBridge 的 HealthManager.Hit / DamageEnemies.DoDamage 调用
};

// 3) FSM 侧（如需读取/驱动 boss 类 FSM，如 Lost Lace Summon Bullets）
var fsm = lostLaceGo.GetComponents<PlayMakerFSM>().First(f => f.Fsm.Name == "Summon Bullets");
fsm.Fsm.SetState("Bullet S Ground 1");                          // 或 SendEventToFsmOnGameObject
```

### 4.3 关键坑

1. **改 `clips` 后必须重建 lookup**（`tk2dSpriteAnimation` 内部私有 `Dictionary<string, AnimationInfo>`），否则 `Play("xxx")` 找不到 clip。
2. **boss 攻击对象是场景专属**：`Hit Stab 1`、`Charge Hit` 只在 `organ_01` / `abyss_cocoon` 场景存在，玩家场景里没有；推荐用玩家自己的 `DamageEnemies` 攻击路径，不要直接实例化 boss 攻击对象（其 `DamageHero` 打的是玩家）。
3. **动画 clip 复用有骨骼/朝向假设**：boss 动画是替身模型（Phantom/Lace 体型），套在 Hornet 上可能出现位置偏移，需测试后调整 pivot/缩放。
4. **`var:Anim`**（Lost Lace 一处 clipName 为变量）表示该处动画名存在 FSM 变量里，注入时要先解析变量值。

---

## 5. 工具链（本次研究使用的脚本）

工作区 `tools/` 下（可复用）：

| 脚本 | 功能 |
|---|---|
| `skong_fsm_extract.py` | 从场景 bundle 提取 PlayMakerFSM（typetree）→ 摘要/详情/完整 JSON |
| `skong_fsm_analyze.py` | 解析 FSM JSON：状态/转换/action 参数（动画 clip、事件、对象引用） |
| `skong_go_inspect.py` | 检查场景 GameObject 的组件构成（确认 DamageHero 等） |
| `skong_fast_scan.py` | 全场景关键词扫描（GameObject 名 + FSM 名） |
| `skong_tk2d_scan.py` | 扫描 tk2d 动画库（clip 清单） |
| `skong_monoscript_dump.py` / `skong_scene_probe.py` | MonoScript 类名映射 / 原始数据探测 |

原始数据：`tools/fsm_dumps/phantom_control.json`（147 状态）、`lostlace_control.json`（206 状态）、`hunterqueen_control.json`（146 状态，机制参考）。

## 6. 下一步建议

1. 选定 1~2 个技能做最小可行验证（建议 Phantom `Stab 1` 与 Lost Lace `Combo Slash`，动画/判定都最简单）。
2. 用运行时探针（CUEP）在 `organ_01` / `abyss_cocoon` 场景确认 boss 动画库 GameObject 名与 clip 实测值。
3. 在 `src/CrestsEvolve/GameInterop/` 落一个 `BossSkillInjector.cs`（注入动画 + 技能状态机），并入现有 HUD/被动体系。
