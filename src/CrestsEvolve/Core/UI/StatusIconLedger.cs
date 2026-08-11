using System;
using System.Collections.Generic;

namespace CrestsEvolve.Core.UI;

/// <summary>
/// 状态图标账本（纯逻辑）：按稳定 Key 注册图标，Feature 只能写自己 Owner 的图标。
/// 任何变更递增 Revision，由 UI 投影层消费。
/// </summary>
public sealed record StatusIconDefinition(string Key, string Owner, int MaxValue);

public sealed record StatusIconValue(
    string Key,
    int Current,
    int Max,
    bool Visible = true,
    string? ColorOverride = null,
    string? Text = null);

public sealed record StatusIconSnapshot(long Revision, IReadOnlyList<StatusIconValue> Icons);

public sealed class StatusIconLedger
{
    private readonly Dictionary<string, Entry> _icons = new(StringComparer.Ordinal);
    private readonly List<string> _order = new();

    public long Revision { get; private set; }

    public event Action<StatusIconSnapshot>? Changed;

    public bool IsRegistered(string key) => _icons.ContainsKey(key);

    public void Register(StatusIconDefinition definition)
    {
        if (definition is null) throw new ArgumentNullException(nameof(definition));
        if (string.IsNullOrWhiteSpace(definition.Key)) throw new ArgumentException("Icon key is required.", nameof(definition));
        if (string.IsNullOrWhiteSpace(definition.Owner)) throw new ArgumentException("Icon owner is required.", nameof(definition));
        if (definition.MaxValue <= 0) throw new ArgumentOutOfRangeException(nameof(definition), "Icon max must be positive.");

        if (_icons.TryGetValue(definition.Key, out var existing))
        {
            if (existing.Owner != definition.Owner)
                throw new InvalidOperationException(
                    $"Icon '{definition.Key}' is owned by '{existing.Owner}', not '{definition.Owner}'.");
            if (existing.Max != definition.MaxValue)
                throw new InvalidOperationException(
                    $"Icon '{definition.Key}' is already registered with max {existing.Max}.");
            return;
        }

        _icons.Add(definition.Key, new Entry(definition.Owner, definition.MaxValue, 0));
        _order.Add(definition.Key);
        Revision++;
        Emit();
    }

    public void RegisterRange(IEnumerable<StatusIconDefinition> definitions)
    {
        if (definitions is null) throw new ArgumentNullException(nameof(definitions));
        foreach (var definition in definitions) Register(definition);
    }

    public void Set(string key, string owner, int current)
    {
        Mutate(key, owner, entry => entry.Current = Clamp(entry, current));
    }

    public void SetMax(string key, string owner, int max)
    {
        if (max <= 0) throw new ArgumentOutOfRangeException(nameof(max), "Icon max must be positive.");
        var entry = Require(key, owner);
        if (entry.Max == max) return;
        entry.Max = max;
        entry.Current = Clamp(entry, entry.Current);
        Revision++;
        Emit();
    }

    public int Add(string key, string owner, int amount)
    {
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
        var entry = Require(key, owner);
        Mutate(key, owner, e => e.Current = Clamp(e, e.Current + amount));
        return entry.Current;
    }

    public int Consume(string key, string owner, int amount = 1)
    {
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
        var entry = Require(key, owner);
        Mutate(key, owner, e => e.Current = Math.Max(0, e.Current - amount));
        return entry.Current;
    }

    public void Reset(string key, string owner)
    {
        Mutate(key, owner, entry => entry.Current = 0);
    }

    public void SetVisible(string key, string owner, bool visible)
    {
        var entry = Require(key, owner);
        if (entry.Visible == visible) return;
        entry.Visible = visible;
        Revision++;
        Emit();
    }

    public void SetColorOverride(string key, string owner, string? colorHex)
    {
        var entry = Require(key, owner);
        if (string.Equals(entry.ColorOverride, colorHex, StringComparison.OrdinalIgnoreCase)) return;
        entry.ColorOverride = colorHex;
        Revision++;
        Emit();
    }

    public void SetText(string key, string owner, string? text)
    {
        var entry = Require(key, owner);
        if (string.Equals(entry.Text, text, StringComparison.Ordinal)) return;
        entry.Text = text;
        Revision++;
        Emit();
    }

    public void ResetAll()
    {
        var changed = false;
        foreach (var entry in _icons.Values)
        {
            if (entry.Current == 0) continue;
            entry.Current = 0;
            changed = true;
        }
        if (!changed) return;
        Revision++;
        Emit();
    }

    public StatusIconSnapshot Snapshot()
    {
        var list = new List<StatusIconValue>(_icons.Count);
        foreach (var key in _order)
        {
            var entry = _icons[key];
            list.Add(new StatusIconValue(key, entry.Current, entry.Max, entry.Visible, entry.ColorOverride, entry.Text));
        }
        return new StatusIconSnapshot(Revision, list);
    }

    private Entry Require(string key, string owner)
    {
        if (!_icons.TryGetValue(key, out var entry))
            throw new InvalidOperationException($"Icon '{key}' is not registered.");
        if (entry.Owner != owner)
            throw new InvalidOperationException($"Icon '{key}' is owned by '{entry.Owner}', not '{owner}'.");
        return entry;
    }

    private void Mutate(string key, string owner, Action<Entry> change)
    {
        var entry = Require(key, owner);
        var before = entry.Current;
        change(entry);
        if (entry.Current == before) return;
        Revision++;
        Emit();
    }

    private void Emit() => Changed?.Invoke(Snapshot());

    private static int Clamp(Entry entry, int value) => Math.Max(0, Math.Min(entry.Max, value));

    private sealed class Entry
    {
        public Entry(string owner, int max, int current)
        {
            Owner = owner;
            Max = max;
            Current = current;
        }

        public string Owner { get; }
        public int Max { get; set; }
        public int Current { get; set; }
        public bool Visible { get; set; } = true;
        public string? ColorOverride { get; set; }
        public string? Text { get; set; }
    }
}
