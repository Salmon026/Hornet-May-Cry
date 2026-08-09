# Probe request: SYS-TOOL-010 / tool catalog

## Goal

导出当前游戏版本全部已注册工具（`ToolItemManager.GetAllTools()`）的：

- `name`（工具 ID，即 `GetToolByName` 入参 / `PlayerData.Tools` key）
- `Type`（Red/Blue/Yellow/Skill）
- `BaseStorageAmount`
- `IsUnlockedNotHidden`
- `SavedData.AmountLeft`

同时验证 `PlayerData.GetToolData/SetToolData`、`ToolItemManager.TryReplenishTools` 的调用链，为 `SYS-TOOL-010/011` 提供 E1 证据。

## In-game reproduction steps

1. 用 CUEP / Cinematic Unity Explorer 进入任意存档。
2. 在 C# 控制台执行：
   ```csharp
   foreach (var t in ToolItemManager.GetAllTools())
       UnityEngine.Debug.Log($"{t.name}|{t.Type}|{t.BaseStorageAmount}|{t.IsUnlockedNotHidden}|{t.SavedData.AmountLeft}");
   ```
3. 分别装备一件红、蓝、黄工具，记录 `ToolItem.name` 与 `ToolItem.Type`。
4. 使用一件红工具直到弹药为 0，再坐椅子，记录 `TryReplenishTools` 前后 `AmountLeft` 变化与调用来源。
5. 在 CUEP 中检查 `PlayerData.instance.Tools` 的 key 列表，确认与第 2 步导出的 `name` 一致。

## Types/methods to locate

- `ToolItemManager.GetAllTools()`
- `ToolItemManager.GetToolByName(string)`
- `ToolItemManager.TryReplenishTools(bool, ToolItemManager+ReplenishMethod)`
- `PlayerData.GetToolData(string)` / `PlayerData.SetToolData(string, ToolItemsData+Data)`
- `ToolItem.Type` / `ToolItem.BaseStorageAmount` / `ToolItem.SavedData`

## CUEP/FSM pages to capture

- CUEP 对象树：`ToolItemManager`（`ManagerSingleton<ToolItemManager>.Instance`）
- 运行时日志（`BepInEx/LogOutput.log` 或 `Player.log`）中第 2 步的输出

## Expected output files

- `artifacts/probes/SYS-TOOL-010/tool-catalog.json`（name/type/storage/unlocked/amount）
- `artifacts/probes/SYS-TOOL-010/runtime-log.txt`
- `artifacts/probes/SYS-TOOL-010/signatures.txt`

拿到证据后：

- 将全量工具 ID 清单从 E3（ItemChanger 交叉验证）升级为 E1；
- 按确认的入口接线 `SYS-TOOL-011` 工具使用/补弹修饰；
- 更新 `config/game-bindings.json` 与 `查证笔记.md`。
