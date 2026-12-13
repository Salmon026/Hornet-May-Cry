# Hornet May Cry

Hollow Knight: Silksong 的 BepInEx 5 插件：用嘲讽键 + 方向快速切换纹章，用 F4–F6 管理配装。

## 功能

### 方向 taunt 切换 crest

按住嘲讽键（游戏内绑定的 taunt，默认 `V`），再按一次方向键：

| 当前纹章 | 切换结果 |
| --- | --- |
| 该方向 2 档 | 1 档 |
| 该方向 1 档 | 2 档 |
| 其他 | 1 档 |

每个方向都有两档，按一次只切一次；按住不放不会连续触发。

### 原地 taunt 随机

不按方向、直接按一下 taunt，执行 `T=` 选项：

| 选项 | 效果 |
| --- | --- |
| `null` | 无 |
| `random crest` | 随机佩戴一枚纹章（默认） |
| `random crest&crest tools` | 随机纹章 + 随机该纹章的工具 |
| `random crest&all tools` | 随机纹章 + 随机该纹章工具 + 随机额外工具槽 |

### 任意位置换装

库存界面里更换纹章、更换工具都不再要求坐在长椅上，随时可以改。

### 快捷键

- `F4`：显示 / 隐藏配置条（8 个方向档位 + `T=`），点按钮展开下拉选择
- `F5`：保存当前 build（所有纹章的工具配装 + 额外工具槽）
- `F6`：恢复上次保存的 build

配置和 build 快照只在内存中，重启游戏后恢复默认配装。

## 默认配装

| 方向 | 1 档 | 2 档 |
| --- | --- | --- |
| ↑ | Witch | Seafarer_v2 |
| ↓ | Hunter_v3 | Spell |
| ← | Reaper | Toolmaster |
| → | Warrior | Wanderer |

`T=` 默认 `random crest`。

## 安装

1. 安装 BepInEx 5（x64）
2. 把 `Hornet May Cry.dll` 放进 `BepInEx/plugins`
3. 启动游戏

## 构建

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1 -Install
```

可选参数：`-GameDir <path>`、`-Csc <csc.exe 路径>`。

## 免责声明

**先存档再玩这个 mod。**

本插件会直接改写纹章与工具的装备状态，可能造成存档异常、进度丢失或其他不可预期的问题。使用前请备份存档；由此产生的一切后果由使用者自行承担，作者不对任何直接或间接损失负责。
