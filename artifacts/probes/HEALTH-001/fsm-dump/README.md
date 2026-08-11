# FSM 静态导出器（只读，不进发布包）

用途：把 Silksong Addressables bundle 里的 PlayMakerFSM 序列化数据静态导出为文本，用于本机查证。
本目录输出 `output/`（102 个 FSM，含生命血 HUD 全部相关 FSM）。

## 依赖

- FSMExpress 源码（解析库）：`工具/01_类库等工具mod/FSMExpress-skong_FSM图表编辑器/`
- `classdata.tpk`：FSMExpress `ReleaseFiles/classdata.tpk`
- 游戏数据：`Hollow Knight Silksong_Data`（Mono Managed + StreamingAssets/aa）
- 运行环境：.NET 8 SDK

## 构建

```powershell
dotnet build FsmDump.csproj -c Release
```

## 运行

```powershell
dotnet run --project FsmDump.csproj -c Release -- <游戏Data目录> <classdata.tpk> <输出目录> [bundle...]
```

不传 bundle 时默认只扫 `hud_assets_all.bundle`（纯视觉，无 FSM）；本次取证命令：

```powershell
dotnet run --project FsmDump.csproj -c Release -- `
  "C:\Program Files (x86)\Steam\steamapps\common\Hollow Knight Silksong\Hollow Knight Silksong_Data" `
  "..\..\..\..\..\工具\01_类库等工具mod\FSMExpress-skong_FSM图表编辑器\ReleaseFiles\classdata.tpk" `
  output `
  "C:\Program Files (x86)\Steam\steamapps\common\Hollow Knight Silksong\Hollow Knight Silksong_Data\StreamingAssets\aa\StandaloneWindows64\coremanagers_assets__gamecameras.bundle" `
  "C:\Program Files (x86)\Steam\steamapps\common\Hollow Knight Silksong\Hollow Knight Silksong_Data\StreamingAssets\aa\StandaloneWindows64\localpoolprefabs_assets_shared.bundle"
```

## 输出

- `fsm-index.txt`：全部 FSM 清单（GO | FSM）。
- `hud-fsms-all.txt`：全部 FSM 详情（事件/变量/状态/转换/Action 参数）。
- `hud-fsms-health.txt`：生命血/健康相关过滤副本。

关键 FSM（查证笔记 1.28）：`Health → Blue Health Control`、`Health 1/2+ → health_display`、
`Blue Health → blue_health_display / Jitter Control`、`Health → Hive Health Regen` 等。
