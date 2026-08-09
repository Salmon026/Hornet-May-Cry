# 反编译证据：Hollow Knight: Silksong Assembly-CSharp.dll

生成日期：2026-08-09
来源程序集：`C:\Program Files (x86)\Steam\steamapps\common\Hollow Knight Silksong\Hollow Knight Silksong_Data\Managed\Assembly-CSharp.dll`
程序集 SHA-256（来自 `artifacts/environment-report.md`）：`70713BB2B1F1B0C4C6B7007FA6A8446CF79818CB5E308C48C094C4D1DE7114BB`
工具：`ilspycmd 10.1.1`（`C:\Users\KiM\.dotnet\tools\ilspycmd.exe`）

生成命令（每个类型一条）：

```powershell
$asm='C:\Program Files (x86)\Steam\steamapps\common\Hollow Knight Silksong\Hollow Knight Silksong_Data\Managed\Assembly-CSharp.dll'
$ref='C:\Program Files (x86)\Steam\steamapps\common\Hollow Knight Silksong\Hollow Knight Silksong_Data\Managed'
$out='工具\反编译-2026-08-09'
foreach($t in @('ToolBase','ToolItem','ToolItemsData','ToolItemManager','ToolCrest','ToolCrestsData','GlobalSettings.Gameplay','PlayerData','ToolItemType')){
  ilspycmd -r $ref -t $t -o $out $asm
}
```

说明：

- 这些文件是本机 Mono 程序集的反编译副本，仅用于开发查证，不进入发布包。
- `*.decompiled.cs` 保留原始类型名/成员名；不要直接把它们作为源码编译进 Mod。
- 摘要与 ID/Key 清单见仓库根目录 `查证笔记.md`。
