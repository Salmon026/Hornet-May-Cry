# 测试报告：Phase 2A 核心事件闭环（2026-08-08）

## 环境

- 游戏：Steam BuildID 22479045，Unity 6000.0.50f1，Mono/x64，BepInEx 5.4.23.4（见 `artifacts/environment-report.md`）。
- 反编译/校验工具：`ilspycmd 10.1.1.8388`；独立控制台程序加载真实 `Assembly-CSharp.dll` 验证 `DynamicPatchResolver`。

## 自动测试

```powershell
dotnet test tests\CrestsEvolve.Core.Tests\CrestsEvolve.Core.Tests.csproj -c Debug
```

结果：**通过 71 / 失败 0 / 跳过 0**（原 62 + 新增 AttackKindMapping 9）。

```powershell
python skills\crests-evolve\scripts\validate_contract.py .
```

结果：**PASSED**（2 个既有警告不变：快捷切换空 catch、game-bindings 资源占位符）。

## 绑定解析验证（对真实游戏程序集）

独立控制台程序调用 `DynamicPatchResolver.Resolve` 输出：

```text
player.attack.resolved: void HeroController::NailHitEnemy(HealthManager, HitInstance)
player.damage.before/after: void HeroController::TakeDamage(GameObject, GlobalEnums.CollisionSide, int, GlobalEnums.HazardType, GlobalEnums.DamagePropertyFlags)
player.heal.request/resolved: void HeroController::AddHealth(int)
player.silk.get: void HeroController::AddSilk(int, bool, SilkSpool+SilkAddSource, bool)
player.silk.spend: void HeroController::TakeSilk(int, SilkSpool+SilkTakeSource)
```

7/7 resolved。过程中发现并修复两个问题：

1. `System.Text.Json 8.x` 在游戏 Mono 上 VTable 崩溃（`Utf8JsonWriter`），并连带破坏游戏自带 `Newtonsoft.Json.UnityConverters` 初始化 → 移除该包，改用游戏自带 `Newtonsoft.Json.dll`（`Private=false`），部署脚本清理旧依赖。
2. `GameBindingConfig` 默认反序列化大小写敏感，手写小写 JSON 绑定不上 → Newtonsoft 默认大小写不敏感，无需额外配置。

## 构建与部署

```powershell
powershell -ExecutionPolicy Bypass -File tools\build.ps1
```

- 编译 0 错误 0 警告。
- 旧 System.Text.Json 运行时依赖已从插件目录清理；插件仅依赖游戏自带程序集。
- `game-bindings.json` 已部署到 `BepInEx\config\CrestsEvolve\`（代码实际读取位置）。

## 游戏内验证结果（2026-08-08 已启动）

- 插件启动干净：7 个事件补丁全部安装，无 TypeLoad/FileNotFoundException；`binding-report.json` 生成且 7/7 resolved。
- `Debug.TraceEvents=true` 下 `SilkChanged`（add/take）已在游戏内实时输出。

## 待游戏内验证（用户操作）

1. 启动游戏，日志无 `FileNotFoundException`；`BepInEx\config\CrestsEvolve\binding-report.json` 生成且 7 项 resolved。
2. 把当前纹章切回原版（消除存档残留 `Yen` 的 “Could not parse crest id Yen” 刷屏）。
3. 战斗操作后确认：
   - 普通攻击敌人 → `AttackResolved`（含 HitIndex/BaseDamage）；
   - 被敌人击中 → `PlayerDamageBefore/After`；
   - 椅子/蓄力治疗 → `HealRequested/HealResolved`，伴随 `SilkChanged(take)`；
   - 杀怪掉丝/拾取 → `SilkChanged(add)`。
4. 每类事件单次操作只出现一次；菜单/过场/暂停不误触发。

## 证据等级

- 绑定：E1（本机反编译 + 反射解析，记录构建号 22479045）。
- 事件行为：待 E1 运行日志确认后正式标记完成；当前为“架构已实现，待本机运行验证”。
