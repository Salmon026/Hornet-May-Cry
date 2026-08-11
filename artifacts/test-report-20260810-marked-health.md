# 测试报告：生命血系统（SYS-HEALTH）

- 日期：2026-08-10
- 版本：0.24.0-marked-health-system
- 命令：
  - `dotnet build src\CrestsEvolve\CrestsEvolve.csproj`：0 错误 0 警告
  - `dotnet test tests\CrestsEvolve.Core.Tests\CrestsEvolve.Core.Tests.csproj`：352 通过 / 0 失败
  - `python skills/crests-evolve/scripts/validate_contract.py .`：PASSED（4 个既有警告）

## 新增测试

| 测试类 | 覆盖 |
|---|---|
| `MarkedHealthServiceTests` | 野兽溢出转红（带/不带生质液瓶）、女巫 Bind 转绿、非 Bind 不转、红血上限 9、蓄力配额绕过、伤害吸收顺序、吸收开关、换纹章转蓝、坐椅/死亡清空 |
| `BeastEnhancementHealTrackerTests` | 配额 0=禁用、普通回血消耗配额、耗尽、重置、非法参数 |
| `MarkedHealthNegotiatorTests` | 全吸收取消、部分吸收降伤、无标记血直通 |
| `UiProjectionTests`（更新） | 红/绿/紫/蓝/碎面甲计数参与投影 |

## 游戏内未验证（明确标注）

- 生质液瓶工具 ID（默认 `Lifeblood Syringe`，U/E3）
- `WarriorState.RageHealTimeLeft` 语义（U）
- 缚丝吸血治疗来源分类（`BindCompleted` 窗口，E3 候选）
- 生命血 HUD 贴图/动画克隆（`MarkedHealthVisualHost` 未启用）
- 蓄力攻击回血次数语义（当前按首段 + AttackId 去重）

探针请求：`artifacts/probes/HEALTH-001/request.md`。
