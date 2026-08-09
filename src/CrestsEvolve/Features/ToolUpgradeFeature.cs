using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.State;
using CrestsEvolve.Core.Tools;
using CrestsEvolve.GameInterop;

namespace CrestsEvolve.Features;

/// <summary>
/// 工具升级系统的运行时入口（SYS-TOOL-001/002）：
/// - 维护升级等级并解析修饰倍率；
/// - 按配置在换纹章/坐椅子/死亡/切场景时清空运行时等级；
/// - 等级来源（UI/道具/存档）尚未绑定，先通过 SetLevel 供探针/后续功能调用。
/// </summary>
public sealed class ToolUpgradeFeature : IDisposable
{
    private readonly ManualLogSource _log;
    private readonly GameEventHub _events;
    private readonly IGameApi _game;
    private readonly ToolUpgradeService _service;
    private readonly ToolUpgradeBalanceOptions _options;

    public ToolUpgradeFeature(
        ManualLogSource log,
        GameEventHub events,
        IGameApi game,
        ToolUpgradeService service,
        ToolUpgradeBalanceOptions options)
    {
        _log = log;
        _events = events;
        _game = game;
        _service = service;
        _options = options;
    }

    public void Start()
    {
        _events.BenchRested += OnBenchRested;
        _events.PlayerDied += OnPlayerDied;
        _events.SceneChanged += OnSceneChanged;
        _events.CrestChanged += OnCrestChanged;
        _log.LogInfo($"Tool upgrade feature started (enabled={_options.Enabled}).");
    }

    /// <summary>
    /// 设置工具升级等级；等级来源尚未绑定，该方法供后续 UI/探针/存档模块调用。
    /// </summary>
    public bool SetLevel(string toolId, int level)
    {
        if (!_options.Enabled || !_service.Enabled) return false;
        if (!_service.SetLevel(toolId, level)) return false;

        var modifiers = ResolveFor(toolId);
        _log.LogInfo(
            $"Tool upgrade changed: tool={toolId}, color={modifiers.Color}, level={modifiers.Level}, " +
            $"damage=×{modifiers.DamageMultiplier:F2}, ammo=×{modifiers.AmmoMultiplier:F2}, " +
            $"cost=×{modifiers.CostMultiplier:F2}, cooldown=×{modifiers.CooldownMultiplier:F2}");
        return true;
    }

    public ToolUpgradeModifiers ResolveFor(string toolId)
    {
        if (_game.TryGetToolColor(toolId, out var color))
            return _service.Resolve(toolId, color);

        _log.LogWarning($"Tool color unresolved for '{toolId}'; returning identity modifiers.");
        return ToolUpgradeModifiers.Identity(toolId, ToolColorKind.Skill);
    }

    private void OnBenchRested() => Reset(ResetReason.BenchRested, _options.ResetOnBench);
    private void OnPlayerDied() => Reset(ResetReason.Died, _options.ResetOnDeath);
    private void OnSceneChanged(string scene) => Reset(ResetReason.SceneChanged, _options.ResetOnSceneChange);
    private void OnCrestChanged(CrestChangedEvent e) => Reset(ResetReason.CrestSwitch, _options.ResetOnCrestSwitch);

    private void Reset(ResetReason reason, bool allowed)
    {
        if (!allowed || !_service.Enabled) return;
        var count = _service.ResetLevels(reason);
        if (count > 0) _log.LogInfo($"Tool upgrade levels reset ({count}) on {reason}.");
    }

    public void Dispose()
    {
        _events.BenchRested -= OnBenchRested;
        _events.PlayerDied -= OnPlayerDied;
        _events.SceneChanged -= OnSceneChanged;
        _events.CrestChanged -= OnCrestChanged;
    }
}
