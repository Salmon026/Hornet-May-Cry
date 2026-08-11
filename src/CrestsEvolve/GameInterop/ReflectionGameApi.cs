using System;
using System.Reflection;
using BepInEx.Logging;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Events;
using CrestsEvolve.Core.Tools;
using CrestsEvolve.GameInterop.Binding;
using UnityEngine;

namespace CrestsEvolve.GameInterop;

public sealed class ReflectionGameApi : IGameApi
{
    private readonly ManualLogSource _log;
    private readonly GameEventHub _events;
    private readonly DynamicPatchResolver _resolver;
    private readonly InvulnerabilityLeaseService _leases;
    private readonly FieldInfo? _healthField;
    private readonly FieldInfo? _maxHealthField;
    private readonly PlayerExplosionSpawner? _explosions;
    private int _trackedHealth;
    private int _trackedMaxHealth = 1;
    private int? _originalMaxHealth;
    private bool _maxHealthProjected;
    private bool _blueHealthWarned;

    public ReflectionGameApi(
        ManualLogSource log,
        GameEventHub events,
        DynamicPatchResolver resolver,
        InvulnerabilityLeaseService leases)
    {
        _log = log;
        _events = events;
        _resolver = resolver;
        _leases = leases;
        _healthField = _resolver.ResolveField("player.health.get");
        _maxHealthField = _resolver.ResolveField("player.maxhealth.get");
        _explosions = new PlayerExplosionSpawner(log, resolver);

        if (_healthField == null || _maxHealthField == null)
        {
            _log.LogWarning(
                "Health field binding is not fully resolved; rage UI will fall back to event-tracked health (unverified).");
            _events.PlayerDamageAfter += OnTrackedDamage;
            _events.HealResolved += OnTrackedHeal;
            _events.BenchRested += OnTrackedBench;
            _events.PlayerDied += OnTrackedDeath;
        }
    }

    public string CurrentCrestId => HeroController.instance?.playerData?.CurrentCrestID ?? "unbound";
    public int CurrentSilk => HeroController.instance?.playerData?.silk ?? 0;
    public int CurrentHealth => ReadHealth(_healthField, _trackedHealth, isHealth: true);
    public int MaxHealth => Math.Max(1, ReadHealth(_maxHealthField, _trackedMaxHealth, isHealth: false));

    public bool TryHeal(int amount, string reason)
    {
        var hero = HeroController.instance;
        if (hero == null || amount <= 0) return false;
        try
        {
            hero.AddHealth(amount);
            return true;
        }
        catch (Exception ex)
        {
            _log.LogError($"TryHeal failed: amount={amount}, reason={reason}, error={ex}");
            return false;
        }
    }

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

    public void AddShards(int amount, string reason)
    {
        if (amount <= 0) return;
        var playerData = PlayerData.instance;
        if (playerData == null) return;
        try
        {
            playerData.AddShards(amount);
        }
        catch (Exception ex)
        {
            _log.LogError($"AddShards failed: amount={amount}, reason={reason}, error={ex}");
        }
    }

    public void AddBlueHealth(int amount, string reason)
    {
        if (amount <= 0) return;
        var gameManager = GameManager.instance;
        if (gameManager == null)
        {
            if (!_blueHealthWarned)
            {
                _blueHealthWarned = true;
                _log.LogWarning("[AddBlueHealth] GameManager.instance unavailable; blue health grant skipped.");
            }
            return;
        }

        for (var i = 0; i < amount; i++)
        {
            try
            {
                gameManager.AddBlueHealthQueued();
            }
            catch (Exception ex)
            {
                if (!_blueHealthWarned)
                {
                    _blueHealthWarned = true;
                    _log.LogWarning($"[AddBlueHealth] AddBlueHealthQueued failed: {ex.Message}");
                }
                return;
            }
        }

        _log.LogDebug($"[AddBlueHealth] granted {amount} blue health (reason={reason}).");
    }

    public void SetBlueHealth(int amount, string reason)
    {
        var playerData = HeroController.instance?.playerData;
        if (playerData == null) return;
        try
        {
            playerData.healthBlue = Math.Max(0, amount);
            _log.LogDebug($"[SetBlueHealth] healthBlue -> {playerData.healthBlue} (reason={reason}).");
        }
        catch (Exception ex)
        {
            _log.LogWarning($"[SetBlueHealth] failed: {ex.Message}");
        }
    }

    public void ClearBlueHealth(string reason)
    {
        try
        {
            var gameManager = GameManager.instance;
            if (gameManager != null) gameManager.QueuedBlueHealth = 0;
            EventRegister.SendEvent(EventRegisterEvents.UpdateBlueHealth);
            gameManager?.UpdateBlueHealth();
            _log.LogDebug($"[ClearBlueHealth] blue health cleared (reason={reason}).");
        }
        catch (Exception ex)
        {
            if (!_blueHealthWarned)
            {
                _blueHealthWarned = true;
                _log.LogWarning($"[ClearBlueHealth] failed: {ex.Message}");
            }
        }
    }

    public void RefreshBlueHealthHud(int? targetCount, string reason)
    {
        try
        {
            var gameManager = GameManager.instance;
            var playerData = HeroController.instance?.playerData;
            if (gameManager == null || playerData == null) return;

            var target = Math.Max(0, targetCount ?? playerData.healthBlue);
            // 自定义模式下 Blue Health Control 的 MAX_BLUE_HEALTH 已被覆盖为 CurrentCap（野兽/女巫 8）。
            var display = target;

            if (BlueHealthHudRebuildDriver.IsRebuilding)
            {
                // 重建进行中：只更新目标，不重复清空/重启，避免掩码位置错乱。
                BlueHealthHudRebuildDriver.RequestRebuild(display, reason);
                return;
            }

            gameManager.QueuedBlueHealth = 0;
            EventRegister.SendEvent(EventRegisterEvents.UpdateBlueHealth);
            gameManager.UpdateBlueHealth(); // 清空现有面罩与 healthBlue

            if (display <= 0) return;
            BlueHealthHudRebuildDriver.StartRebuild(display, reason);
            _log.LogDebug($"[BlueHealthHud] rebuild scheduled: logical={display} (reason={reason}).");
        }
        catch (Exception ex)
        {
            if (!_blueHealthWarned)
            {
                _blueHealthWarned = true;
                _log.LogWarning($"[BlueHealthHud] refresh failed: {ex.Message}");
            }
        }
    }

    public void SetTemporaryCharmLevelOffset(int offset, string source) =>
        _log.LogWarning($"Charm level projection is not bound yet. offset={offset}, source={source}");

    public void SetTemporaryMaxHealth(int? maxHealth)
    {
        var playerData = HeroController.instance?.playerData;
        if (playerData == null) return;

        try
        {
            if (maxHealth.HasValue && maxHealth.Value > 0)
            {
                if (!_maxHealthProjected)
                {
                    _originalMaxHealth = playerData.maxHealth;
                    _maxHealthProjected = true;
                }
                playerData.maxHealth = maxHealth.Value;
                _trackedMaxHealth = maxHealth.Value;
                if (playerData.health > playerData.maxHealth)
                {
                    playerData.health = playerData.maxHealth;
                }
                EventRegister.SendEvent(EventRegisterEvents.HealthUpdate);
                _log.LogDebug($"[Rage] temporary max health projection -> {maxHealth.Value} (original={_originalMaxHealth}).");
                return;
            }

            if (_maxHealthProjected)
            {
                if (_originalMaxHealth.HasValue)
                {
                    playerData.maxHealth = _originalMaxHealth.Value;
                    _trackedMaxHealth = _originalMaxHealth.Value;
                }
                EventRegister.SendEvent(EventRegisterEvents.HealthUpdate);
                _maxHealthProjected = false;
                _originalMaxHealth = null;
                _log.LogDebug("[Rage] temporary max health projection restored.");
            }
        }
        catch (Exception ex)
        {
            _log.LogWarning($"[Rage] SetTemporaryMaxHealth failed: {ex.Message}");
        }
    }

    public IDisposable AcquireInvulnerability(string source, double maxDurationSeconds) =>
        _leases.Acquire(source, maxDurationSeconds);

    public bool TryInvokeVanillaAction(string bindingId)
    {
        _log.LogWarning($"Vanilla action is not bound: {bindingId}");
        return false;
    }

    public void SpawnAdditionalDamage(AdditionalDamageCommand command) =>
        _log.LogWarning($"Additional damage spawn is not bound: {command}");

    public bool SpawnPlayerExplosion(double damage, string sourceTag, float radius) =>
        _explosions?.Spawn(damage, radius) ?? false;

    public bool SpawnPlayerExplosionAt(double damage, string sourceTag, float radius, Vector3 position) =>
        _explosions?.SpawnAt(damage, radius, position) ?? false;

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

    public void Dispose()
    {
        _events.PlayerDamageAfter -= OnTrackedDamage;
        _events.HealResolved -= OnTrackedHeal;
        _events.BenchRested -= OnTrackedBench;
        _events.PlayerDied -= OnTrackedDeath;
    }

    private int ReadHealth(FieldInfo? field, int fallback, bool isHealth)
    {
        try
        {
            var playerData = HeroController.instance?.playerData;
            if (playerData == null) return fallback;
            if (field != null) return (int)field.GetValue(playerData);
            // 绑定未解析时回退到编译期字段（E1），异常再落到事件推算。
            return isHealth ? playerData.health : playerData.maxHealth;
        }
        catch (Exception ex)
        {
            _log.LogWarning($"Health field read failed; using tracked fallback. {ex.Message}");
        }
        return fallback;
    }

    private void OnTrackedDamage(PlayerDamageEvent e)
    {
        if (e.Cancelled) return;
        _trackedHealth = Math.Max(0, _trackedHealth - e.MaskDamage);
    }

    private void OnTrackedHeal(HealEvent e) =>
        _trackedHealth = Math.Min(_trackedMaxHealth, _trackedHealth + e.Applied);

    private void OnTrackedBench() => _trackedHealth = _trackedMaxHealth;
    private void OnTrackedDeath() => _trackedHealth = 0;

    private sealed class NoopDisposable : IDisposable { public void Dispose() { } }
}
