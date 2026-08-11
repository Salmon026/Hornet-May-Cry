# IceCloakMod 反编译说明

本目录为 `IceCloakMod.dll` 的反编译源码工程，由 ilspycmd 生成。

## 来源与校验

- 源程序集：`../IceCloakMod.dll`
- 插件 GUID：`com.silksong.icecloak`，显示名 "Ice Cloak Tool"，版本 1.0
- SHA-256：`B88AEE29A69F3A4206464D1928B81E9ABFF24C53F8A1AFF599264CEF66D6DAA9`
- 反编译工具：`ilspycmd` 10.1.1.8388（ILSpy 10.1.1.8388）
- 引用程序集：本机游戏 `Hollow Knight Silksong_Data\Managed`（用于还原枚举/类型名）

生成命令（在仓库根目录执行）：

```powershell
ilspycmd --nested-directories -p `
  -o "工具/02_特殊功能玩法实现mod/Silksong-IceCloakTool-main/Decompiled" `
  -r "C:\Program Files (x86)\Steam\steamapps\common\Hollow Knight Silksong\Hollow Knight Silksong_Data\Managed" `
  --disable-updatecheck `
  "工具/02_特殊功能玩法实现mod/Silksong-IceCloakTool-main/IceCloakMod.dll"
```

## 文件

- `IceCloakMod.cs`：完整反编译源码（单一主类 `IceCloakMod`）
- `IceCloakMod.csproj` / `Properties/AssemblyInfo.cs`：ilspycmd 生成的工程与程序集信息

## 功能分析

该 mod 通过 Harmony patch + 运行时反射创建自定义工具 "Ice Cloak"，并附带充能条 UI 与一套"冰冲刺"玩法。

### 自定义工具获取

- 存档加载时（`GameManager.SetLoadedGameData` Postfix）用 `ToolItemBasic` 创建一个名为 `IceDash`、类型 `Blue` 的新工具，复制 "Revenge Crystal" 的 `countKey`，`BaseStorageAmount=0`，运行时反射塞进 `ToolItemManager.toolItems` 列表。
- 解锁条件：**Pinstress Tool 已解锁未隐藏 且 Revenge Crystal 已解锁**。两者任一解锁事件都会联动解锁 Ice Cloak；锁定 Pinstress Tool 会连带锁定 Ice Cloak。
- 解锁 Ice Cloak 时会把 Revenge Crystal 隐藏；锁定 Ice Cloak 时恢复显示 Revenge Crystal。
- 本地化：Hook `Language.Has/Get`，注入 `Tools` 表 `ICEDASH_NAME` / `ICEDASH_DESC`。

### 充能条（左侧 GUI）

- 满值 `maxCharge = 100`。玩家受伤时无条件 `Charge += 伤害 × 3`（**不检查是否装备**）；装备时第一段命中敌人 `+5`；装备时 `HeroHealed` 事件 `+10`；装备且未满充能时冲刺 `+1`。
- 1.5 秒内没有新充能来源后，每秒衰减 2 点；坐长椅清空；`Charge` 只增不减上限由 `Mathf.Clamp01` 绘制截断。
- `OnGUI` 用 IMGUI 在屏幕左侧画竖条（灰底、青/亮青充能），只在装备且游戏处于 PLAYING 时显示。

### 冰冲刺

- 条件：装备 Ice Cloak、非冲刺中途、`Charge >= 100`、冷却 `CoolDown >= 2s`、按住上或下方向键（`HeroController.instance.vertical_input != 0`）。
- 触发后：
  1. 反射调用 `HeroController.StartInvulnerable(INVUL_TIME_SILKDASH + 0.2)` 获得比丝线冲刺更长的无敌；
  2. 向 `HeroController.skillEventTarget`（PlayMakerFSM）发 `"SILK CHARGE"` 事件，复用原版丝线冲刺 FSM；
  3. 通过 `PlayMakerFSM.SendEvent` 的 Prefix/Postfix 记录该事件要消耗的丝线（`min(当前丝线, SilkSkillCost)`）并在事件后 `AddSilk` 返还，实现"冰冲刺不扣丝"。
- 消耗：清空充能并进入 2 秒冷却。

### 死亡复活（默认未启用）

- `Die` Prefix 中存在"满充能时死亡触发复活演出并加 3 血"的代码，但开关字段 `reviveEnabled` 恒为 `false`，且没有任何地方把它置为 `true`，因此该分支实际不可触发（属于预留/未完成功能）。

## 注意

- 反编译源码仅供学习参考，属于第三方 mod（证据等级 E3），不能仅凭它断言当前游戏版本的内部 Key/签名，正式接入仍需按仓库规范做本机反编译/探针验证。
- 代码中的 `"SILK CHARGE"`、`"Pinstress Tool"`、`"Revenge Crystal"` 等均为第三方 mod 中出现的字符串，尚未在本机程序集验证。
