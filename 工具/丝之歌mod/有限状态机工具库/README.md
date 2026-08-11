# Silksong.FsmUtil

This is a library for mods to make FSM edits easier.

## Installation

To add Silksong.FsmUtil to your mod, add the following line to your .csproj:
```
<PackageReference Include="Silksong.FsmUtil" Version="0.3.12" />
```
The most up to date version number can be retrieved from [Nuget](https://www.nuget.org/packages/Silksong.FsmUtil).

You will also need to add a dependency to your thunderstore.toml:
```
silksong_modding-FsmUtil = "0.3.12"
```
The version number does not matter hugely, but the most up to date number can be retrieved from
[Thunderstore](https://thunderstore.io/c/hollow-knight-silksong/p/silksong_modding/FsmUtil/).
If manually uploading, instead copy the dependency string from the Thunderstore link.

It is recommended to add FsmUtil as a BepInEx dependency by putting the following attribute
onto your plugin class, below the BepInAutoPlugin attribute.
```
[BepInDependency("org.silksong-modding.fsmutil")]
```

# EUPL
                      Copyright (c) 2026 silksong-modding
                      Licensed under the EUPL-1.2
https://joinup.ec.europa.eu/collection/eupl/eupl-text-eupl-12


# Silksong.FsmUtil（丝之歌有限状态机工具库）

这是一个让 Mod 更容易编辑 FSM（有限状态机）的工具库。

## 安装方法

要将 Silksong.FsmUtil 添加到你的 Mod 中，请在 .csproj 文件中添加以下行：
```
<PackageReference Include="Silksong.FsmUtil" Version="0.3.12" />
```
最新版本号可从 [Nuget](https://www.nuget.org/packages/Silksong.FsmUtil) 获取。

同时需要在 thunderstore.toml 文件中添加依赖：
```
silksong_modding-FsmUtil = "0.3.12"
```
版本号不是特别关键，但最新版本可从
[Thunderstore](https://thunderstore.io/c/hollow-knight-silksong/p/silksong_modding/FsmUtil/) 获取。
如果是手动上传，请从 Thunderstore 链接复制依赖字符串。

建议将 FsmUtil 作为 BepInEx 依赖添加，在插件类的 BepInAutoPlugin 属性下方添加以下属性：
```
[BepInDependency("org.silksong-modding.fsmutil")]
```

## EUPL 许可证
                      版权所有 (c) 2026 silksong-modding
                      根据 EUPL-1.2 许可证授权
https://joinup.ec.europa.eu/collection/eupl/eupl-text-eupl-12

---

## 通俗解释

### **这是什么？**
这是一个**游戏行为编辑工具包**，专门用于修改《空洞骑士：丝之歌》中角色的行为逻辑。

### **FSM（有限状态机）是什么？**
想象游戏角色是个**有固定习惯的人**：

**例子：敌人的行为**
```
状态1：巡逻
    ↓
看到玩家 → 切换到状态2
    ↓
状态2：追击
    ↓
玩家跑远 → 切换到状态3
    ↓
状态3：返回原位 → 回到状态1
```

**FSM就是**：
- 定义了角色有哪些"状态"（巡逻、追击、攻击等）
- 定义了状态之间如何切换（看到玩家 → 追击）
- 定义了每个状态下做什么（巡逻时走来走去）

### **这个工具库有什么用？**

**没有 FsmUtil 时（困难模式）：**
```
Mod作者想：让敌人追击更快
    ↓
需要懂复杂的底层代码
    ↓
可能改错地方导致游戏崩溃
    ↓
调试困难
```

**有 FsmUtil 时（简单模式）：**
```
Mod作者想：让敌人追击更快
    ↓
用工具库的简单函数
    ↓
FsmUtil.FindState("追击") → 找到状态
FsmUtil.ModifySpeed(2.0) → 速度加倍
    ↓
完成！代码简洁，不易出错
```

### **实际应用例子**

```csharp
// 用 FsmUtil 修改敌人行为
// 1. 让敌人攻击频率加倍
FsmUtil.ModifyAttackCooldown(enemyFSM, 0.5); // 原来是1秒，现在0.5秒

// 2. 添加新行为：敌人受伤后逃跑
FsmUtil.AddNewState(enemyFSM, "逃跑", RunAwayBehavior);

// 3. 修改条件：敌人看到玩家距离从10米减到5米
FsmUtil.ModifyDetectionRange(enemyFSM, 5.0);
```

### **为什么要用这个库？**

1. **安全性**：减少改错代码导致崩溃的风险
2. **简便性**：几行代码完成复杂修改
3. **标准化**：所有Mod作者用相同方法，减少冲突
4. **维护性**：代码更清晰，容易理解和修改

### **对普通玩家的意义**

虽然玩家不直接使用，但你会体验到：
- **更多高质量Mod**：作者能更容易制作复杂的行为Mod
- **更稳定Mod**：减少崩溃和bug
- **更创意玩法**：作者能实现更多有趣的行为修改

比如：
- 让Boss有新的攻击模式
- 让NPC有更智能的对话行为
- 添加全新的敌人类型
- 修改游戏机制（如平台移动方式）

### **安装步骤（简单理解）**

Mod作者需要做三件事：
1. **告诉编译器**：我要用这个工具包（.csproj文件）
2. **告诉发布平台**：我的Mod需要这个工具包（thunderstore.toml）
3. **告诉游戏加载器**：先加载工具包再加载我的Mod（BepInDependency）

---

**一句话总结**：这是给Mod作者的"行为编辑器"，让他们能像搭积木一样修改游戏角色的行为，而不是从零开始写复杂代码。












