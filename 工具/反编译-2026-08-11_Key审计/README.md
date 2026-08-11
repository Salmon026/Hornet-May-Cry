# 反编译：Key 审计补充（ilspycmd，2026-08-11）

## 来源

| 项 | 值 |
|---|---|
| 程序集 | `C:\Program Files (x86)\Steam\steamapps\common\Hollow Knight Silksong\Hollow Knight Silksong_Data\Managed\Assembly-CSharp.dll` |
| 程序集 SHA-256 | `70713BB2B1F1B0C4C6B7007FA6A8446CF79818CB5E308C48C094C4D1DE7114BB` |
| MVID | `d16b7df8836a4f5694711c32983a4eee` |
| Steam BuildID | 22479045（`appmanifest_1030300.acf`） |
| 工具 | ilspycmd 10.1.1.8388（`C:\Users\KiM\.dotnet\tools\ilspycmd.exe`） |
| 日期 | 2026-08-11 |

## 生成命令

```powershell
$out = '工具/反编译-2026-08-11_Key审计'
$asm = 'C:\Program Files (x86)\Steam\steamapps\common\Hollow Knight Silksong\Hollow Knight Silksong_Data\Managed\Assembly-CSharp.dll'
ilspycmd -t InputHandler -o $out $asm
ilspycmd -t ToolItemsData -o $out $asm
ilspycmd -t ToolItemLiquidsData -o $out $asm
```

## 文件清单

| 文件 | 内容 | 关键结论 |
|---|---|---|
| `InputHandler.decompiled.cs` | `InputHandler : ManagerSingleton<InputHandler>` | `public HeroActions inputActions;` 是公开字段；`InputHandler.Instance` 可直达 |
| `ToolItemsData.decompiled.cs` | `ToolItemsData.Data` | `public int AmountLeft;` 工具剩余量 |
| `ToolItemLiquidsData.decompiled.cs` | `ToolItemLiquidsData.Data` | `RefillsLeft / SeenEmptyState / UsedExtra` 液体系工具补液数据 |

## 与代码的对应

- `DashStateAccessor` 改用 `InputHandler.Instance.inputActions.Dash.IsPressed`（E1，替代反射链）。
- `ArchitectToolRepairPatch` 对 `ToolItemStatesLiquid` 额外调用 `RefillRefills(false)`，补满液体系工具。
- `HeroActions.Dash` 的 memberId 证据见 `工具/反编译-2026-08-11_亡怒输入与状态MCP/HeroActions_input_actions.cs`。
