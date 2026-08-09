# 测试报告：数值中心 Balance Center（2026-08-08）

## 内容

- `Core/Balance`：Hunter/SilkMother/Safety 纯数据 options，默认值与范围校验；非法值回退默认并告警。
- `Features/BalanceBinder`：BepInEx ConfigFile 分节绑定（`Hunter`/`SilkMother`/`Safety`，F1 可调）。
- 猎手模块：连击时长/阈值/护符偏移/超级亡怒数值全部来自 `HunterBalanceOptions`；`Hunter.Enabled=false` 不订阅攻击事件。
- 复用：CrestOptimizer（MIT）配置表结构思路已落地并署名；BetterReaper（MIT）数值线索入 docs/02；GPL/无许可证源只做行为参考。

## 自动测试

```powershell
dotnet test tests\CrestsEvolve.Core.Tests\CrestsEvolve.Core.Tests.csproj -c Debug
```

预期：**通过 108 / 失败 0**（新增 Balance 校验 11 + 猎手模块 4）。

```powershell
python skills\crests-evolve\scripts\validate_contract.py .
```

预期：PASSED。

## 待游戏内验证（用户操作，我读日志）

1. F1 配置菜单出现 `Hunter` 段及全部数值键。
2. 把 `Hunter.StackDurationSeconds` 改为 5 → 重启游戏 → 打怪日志连击到期行为按 5 秒工作。
3. 把 `Hunter.Enabled` 改为 false → 重启 → 打怪不再输出猎手模块日志。
4. 数值非法（如阈值相等）→ 日志出现 “Balance config invalid” 且回退默认。
