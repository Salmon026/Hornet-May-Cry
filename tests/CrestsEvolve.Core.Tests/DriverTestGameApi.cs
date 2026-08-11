using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Tools;
using CrestsEvolve.GameInterop;
using UnityEngine;

namespace CrestsEvolve.Core.Tests;

internal sealed class DriverTestGameApi : IGameApi
{
    public string CurrentCrestId { get; set; } = "none";
    public int CurrentSilk { get; set; }
    public int CurrentHealth { get; set; }
    public int MaxHealth { get; set; } = 1;
    public List<int?> MaxHealthProjections { get; } = new();
    private int? _originalMaxHealth;

    public bool TryHeal(int amount, string reason) => true;
    public bool TrySpendSilk(int amount, string reason) => true;
    public void AddSilk(int amount, string reason) { }
    public void AddShards(int amount, string reason) { }
    public void AddBlueHealth(int amount, string reason) { }
    public void SetBlueHealth(int amount, string reason) { }
    public void ClearBlueHealth(string reason) { }
    public void RefreshBlueHealthHud(int? targetCount, string reason) { }
    public void SetTemporaryCharmLevelOffset(int offset, string source) { }
    public void SetTemporaryMaxHealth(int? maxHealth)
    {
        MaxHealthProjections.Add(maxHealth);
        if (maxHealth.HasValue)
        {
            _originalMaxHealth ??= MaxHealth;
            MaxHealth = maxHealth.Value;
        }
        else if (_originalMaxHealth.HasValue)
        {
            MaxHealth = _originalMaxHealth.Value;
            _originalMaxHealth = null;
        }
    }
    public IDisposable AcquireInvulnerability(string source, double maxDurationSeconds) => new Noop();
    public bool TryInvokeVanillaAction(string bindingId) => true;
    public void SpawnAdditionalDamage(AdditionalDamageCommand command) { }
    public bool SpawnPlayerExplosion(double damage, string sourceTag, float radius) => true;
    public bool SpawnPlayerExplosionAt(double damage, string sourceTag, float radius, Vector3 position) => true;
    public bool TryGetToolColor(string toolId, out ToolColorKind color)
    {
        color = ToolColorKind.Skill;
        return false;
    }

    public void Dispose() { }

    private sealed class Noop : IDisposable
    {
        public void Dispose() { }
    }
}
