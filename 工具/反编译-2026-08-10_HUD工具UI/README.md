# 反编译证据：Hollow Knight: Silksong HUD / 工具圆环图标

生成日期：2026-08-10
来源程序集：`C:\Program Files (x86)\Steam\steamapps\common\Hollow Knight Silksong\Hollow Knight Silksong_Data\Managed\Assembly-CSharp.dll`
程序集 SHA-256（本机复算）：`70713BB2B1F1B0C4C6B7007FA6A8446CF79818CB5E308C48C094C4D1DE7114BB`
工具：`ilspycmd 10.1.1`（`C:\Users\KiM\.dotnet\tools\ilspycmd.exe`）

生成命令（每个类型一条）：
```powershell
$asm='C:\Program Files (x86)\Steam\steamapps\common\Hollow Knight Silksong\Hollow Knight Silksong_Data\Managed\Assembly-CSharp.dll'
$ref='C:\Program Files (x86)\Steam\steamapps\common\Hollow Knight Silksong\Hollow Knight Silksong_Data\Managed'
$out='工具\反编译-2026-08-10_HUD工具UI'
foreach($t in @('ToolHudIcon','RadialHudIcon','RadialHudSwitchModeSettings','DeliveryHudIcon','HudCanvas','HudScalePositioner','HudGlobalHide','BindOrbHudFrame','ToolUsageCounter','ToolItemLerpStates','ToolItemStates','ToolItemToggleState','ToolItemLimiter','GlobalSettings.UI','LiquidReserveCounter','LiquidMeter','ExtraToolSlotUIMsg')){
  ilspycmd -r $ref -t $t -o $out $asm
}
```

说明：

- 这些文件仅用于本地开发查证，不进入发布包。
- 关键结论：
  - `RadialHudIcon` 是游戏 HUD 圆环图标基类（`SpriteRenderer icon` + `UnityEngine.UI.Image radialImage/radialImageBg` + `templateNotch`，`fillAmount = amountLeft / storageAmount`）。
  - `ToolHudIcon : RadialHudIcon` 是工具图标实现：红色（`ToolItemType.Red`）等三色圆环颜色来自 `UI.GetToolTypeColor(CurrentTool.Type)`，数量来自 `PlayerData.GetToolData(name).AmountLeft` 与 `ToolItemManager.GetToolStorageAmount`。
  - `HudCanvas` / `HudGlobalHide` / `HudScalePositioner` 控制 HUD 显隐与缩放布局。
  - `BindOrbHudFrame` 是丝球/纹章 HUD 根组件，Needleforge 0.9.0 在其 `Awake` 上 Postfix 挂载自定义 HUD 根节点。
- 尚未验证的运行时证据：HUD 场景/预制体对象路径、`ToolHudIcon` 实例数量与挂点、`toolTypeColors` 实际颜色值（需 CUEP / 运行探针导出）。
