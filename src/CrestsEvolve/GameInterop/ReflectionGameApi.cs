using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Tools;
using CrestsEvolve.GameInterop.Binding;

namespace CrestsEvolve.GameInterop;

public sealed class ReflectionGameApi : IGameApi
{
    private readonly ManualLogSource _log;
    private readonly GameEventHub _events;
    private readonly DynamicPatchResolver _resolver;

    public ReflectionGameApi(ManualLogSource log, GameEventHub events, DynamicPatchResolver resolver)
    {
        _log = log;
        _events = events;
        _resolver = resolver;
    }

    public string CurrentCrestId => HeroController.instance?.playerData?.CurrentCrestID ?? "unbound";
    public int CurrentSilk => HeroController.instance?.playerData?.silk ?? 0;

    public bool TrySpendSilk(int amount, string reason)
    {
        var hero = HeroController.instance;
        if (hero?.playerData == null) return false;
        if (amount < 0) return false;
        if (hero.playerData.silk < amount) return false;
        try
        {
            hero.TakeSilk(amount, SilkSpool.SilkTakeSource.ActiveUse);
            return true;
        }
        catch (Exception ex)
        {
            _log.LogError($"TrySpendSilk failed: amount={amount}, reason={reason}, error={ex}");
            return false;
        }
    }

    public void AddSilk(int amount, string reason)
    {
        var hero = HeroController.instance;
        if (hero == null || amount <= 0) return;
        try
        {
            hero.AddSilk(amount, false, SilkSpool.SilkAddSource.Normal, false);
        }
        catch (Exception ex)
        {
            _log.LogError($"AddSilk failed: amount={amount}, reason={reason}, error={ex}");
        }
    }

    public void SetTemporaryCharmLevelOffset(int offset, string source) =>
        _log.LogWarning($"Charm level projection is not bound yet. offset={offset}, source={source}");

    public IDisposable AcquireInvulnerability(string source, double maxDurationSeconds) =>
        new NoopDisposable();

    public bool TryInvokeVanillaAction(string bindingId)
    {
        _log.LogWarning($"Vanilla action is not bound: {bindingId}");
        return false;
    }

    public void SpawnAdditionalDamage(AdditionalDamageCommand command) =>
        _log.LogWarning($"Additional damage spawn is not bound: {command}");

    public bool TryGetToolColor(string toolId, out ToolColorKind color)
    {
        color = ToolColorKind.Skill;
        if (string.IsNullOrWhiteSpace(toolId)) return false;
        try
        {
            var tool = ToolItemManager.GetToolByName(toolId);
            if (tool == null) return false;
            color = tool.Type switch
            {
                ToolItemType.Red => ToolColorKind.Red,
                ToolItemType.Blue => ToolColorKind.Blue,
                ToolItemType.Yellow => ToolColorKind.Yellow,
                _ => ToolColorKind.Skill,
            };
            return true;
        }
        catch (Exception ex)
        {
            _log.LogWarning($"TryGetToolColor failed for '{toolId}': {ex.Message}");
            return false;
        }
    }

    public void Dispose() { }
    private sealed class NoopDisposable : IDisposable { public void Dispose() { } }
}
