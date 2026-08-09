# 测试报告：横向共享系统第二批（2026-08-09）

## 内容

- `MarkedHealthLedger`：红/绿/紫/蓝四池 + 碎面甲恢复（3 点=1 次，上限 9）；`TransferMarkedToBlue` 切换纹章转蓝血（BEA-014/WIT-014）；负数/上限/余数钳制；`ResetTransient`。
- `VirtualToolInventory`：虚拟库存（不改原版库存）、`TryConsume/Add/Replenish`、`ToolShortage`/`ToolReplenishRequested` 事件。
- `VirtualToolService.TryUseVirtual`：虚拟工具 + 资源事务；资源不足/动作失败/异常均归还虚拟工具，库存守恒。
- `SilkShieldStateService`：`SetActive(source)` 驱动 `SilkShieldNegotiator`（纯横向默认关闭，行为不变）。
- Balance：新增 `Health`/`Tools` 分节与校验。

## 自动测试

```powershell
dotnet test tests\CrestsEvolve.Core.Tests\CrestsEvolve.Core.Tests.csproj -c Debug
```

结果：**通过 200 / 失败 0 / 跳过 0**（166 + 34：MarkedHealthLedger 13、VirtualToolInventory 7、TryUseVirtual 5、SilkShieldStateService 6、Balance 3）。

```powershell
python skills\crests-evolve\scripts\validate_contract.py .
```

结果：**PASSED**（4 个既有警告）。

## 游戏内验证（待用户操作，我读日志）

1. 普通被打：日志无 “Damage cancelled”（护盾未激活）。
2. F1 配置菜单出现 `Health`/`Tools` 分节。
3. 未来 MOT 激活护盾后：日志出现裁决且扣血符合 `SilkShieldNegotiator` 结果。

## 基线

- M0 提交：`72390f1`（0.11.0 baseline，138 文件，+7209/-1903）。
