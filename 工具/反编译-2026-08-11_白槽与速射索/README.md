# 反编译记录：白槽与速射索（2026-08-11）

- 来源程序集：`C:\Program Files (x86)\Steam\steamapps\common\Hollow Knight Silksong\Hollow Knight Silksong_Data\Managed\Assembly-CSharp.dll`
- SHA-256：`70713BB2B1F1B0C4C6B7007FA6A8446CF79818CB5E308C48C094C4D1DE7114BB`
- 生成命令：

```powershell
ilspycmd -t InventoryItemToolManager Assembly-CSharp.dll > InventoryItemToolManager.cs
ilspycmd -t InventoryToolCrestSlot Assembly-CSharp.dll > InventoryToolCrestSlot.cs
ilspycmd -t InventoryItemGrid Assembly-CSharp.dll > InventoryItemGrid.cs
ilspycmd -t HeroController Assembly-CSharp.dll > HeroController.cs
```

用途：确认白槽蓝/黄工具装备所需的 `StartSelection/EndSelection/IsSlotInvalid/GetAvailableSlot/GetAvailableSlotCount/PlaceTool` 与速射索自动投掷链 `ThrowTool/willThrowTool/queuedAutoThrowTool`。
