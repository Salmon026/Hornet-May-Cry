# 反编译证据：生命血 HUD / 面罩 / FSM 关联类

生成日期：2026-08-11
来源程序集：`C:\Program Files (x86)\Steam\steamapps\common\Hollow Knight Silksong\Hollow Knight Silksong_Data\Managed\Assembly-CSharp.dll`
程序集 SHA-256：`70713BB2B1F1B0C4C6B7007FA6A8446CF79818CB5E308C48C094C4D1DE7114BB`
工具：`ilspycmd 10.1.1`（`C:\Users\KiM\.dotnet\tools\ilspycmd.exe`）

生成命令（每个类型一条）：

```powershell
$asm='C:\Program Files (x86)\Steam\steamapps\common\Hollow Knight Silksong\Hollow Knight Silksong_Data\Managed\Assembly-CSharp.dll'
$ref='C:\Program Files (x86)\Steam\steamapps\common\Hollow Knight Silksong\Hollow Knight Silksong_Data\Managed'
$out='工具\反编译-2026-08-11_生命血HUD与FSM'
foreach($t in @('BlueHealth','LifebloodState','HealthSpecialHealIndicator','MaskerBase','MaskerBlackout','OverMaskerBase','OverMaskerRenderer','Remasker','Unmasker','SaveProfileHealthBar','HealthCocoon','HealthFlyer','LifebloodGlob','LifebloodPustule','LifebloodPustuleSubWither','SpatterHealth','HutongGames.PlayMaker.Actions.CanAddBlueHealth','HutongGames.PlayMaker.Actions.HeroRegenGainHealth','HutongGames.PlayMaker.Actions.ScreenFlashLifeblood','HutongGames.PlayMaker.Actions.SetHealthManagerReset','HutongGames.PlayMaker.Actions.SendHealthManagerDeathEvent','HutongGames.PlayMaker.Actions.GetHealthManagerPhysicalPusher','HutongGames.PlayMaker.Actions.CheckHudVisible','HutongGames.PlayMaker.Actions.SetRemaskerExited','EventRegisterEvents','GameManager','HeroController','PlayerData','GlobalSettings.Effects','GlobalSettings.UI','FSMUtility','EventRegister','GameplayTimer','JitterSelf','PersonalObjectPool')){
  ilspycmd -r $ref -t $t -o $out $asm
}
```

说明：

- 这些文件仅用于本地开发查证，不进入发布包。
- `HeroController.decompiled.cs` / `PlayerData.decompiled.cs` / `GameManager.decompiled.cs` 是大文件，直接搜关键词即可（生命血相关行号见根目录 `查证笔记.md` 1.28）。
- FSM 本体不在 Assembly-CSharp.dll，而在 Addressables bundle 的 PlayMakerFSM 序列化数据中；全量导出见 `artifacts/probes/HEALTH-001/fsm-dump/output/`。
- `Remasker` / `MaskerBase` / `Unmasker` 等是“世界地图遮罩”组件，**不是**生命血面罩 HUD，勿混淆。
