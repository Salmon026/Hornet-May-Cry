using System;
using CrestsEvolve.Core.UI;

namespace CrestsEvolve.Features.Tools;

/// <summary>
/// Dice dual mode: yellow 8/8 (each tick = 5% block chance), white 12/12 (each tick = 1% crit chance).
/// While Ionia is equipped the dice icon is always visible in white mode; under the Wanderer crest
/// the ring shows the effective crit chance, otherwise 0. Without Ionia it follows the original
/// rules (visible only when equipped; exclusive crest turns it white).
/// </summary>
public sealed class DiceToolState
{
    public const string ToolName = "Magnetite Dice";

    private readonly StatusIconLedger _ledger;
    private readonly Func<bool> _isWhiteMode;
    private readonly Func<bool> _isDiceEquipped;
    private readonly Func<bool> _isIoniaEquipped;
    private readonly Func<bool> _isWandererCrest;
    private readonly Func<float> _blockChance;
    private readonly Func<float> _critChance;
    private readonly Func<float> _effectiveCritChance;

    public DiceToolState(
        StatusIconLedger ledger,
        Func<bool> isWhiteMode,
        Func<bool> isDiceEquipped,
        Func<bool> isIoniaEquipped,
        Func<bool> isWandererCrest,
        Func<float> blockChance,
        Func<float> critChance,
        Func<float> effectiveCritChance)
    {
        _ledger = ledger;
        _isWhiteMode = isWhiteMode;
        _isDiceEquipped = isDiceEquipped;
        _isIoniaEquipped = isIoniaEquipped;
        _isWandererCrest = isWandererCrest;
        _blockChance = blockChance;
        _critChance = critChance;
        _effectiveCritChance = effectiveCritChance;
    }

    public void Tick()
    {
        var key = ToolCatalog.IconKey(ToolName);
        if (_isIoniaEquipped())
        {
            var ioniaTicks = _isWandererCrest()
                ? Math.Min(12, (int)Math.Floor(Math.Max(0f, _effectiveCritChance()) * 100f))
                : 0;
            _ledger.SetMax(key, "tool-equip", 12);
            _ledger.SetVisible(key, "tool-equip", true);
            _ledger.Set(key, "tool-equip", ioniaTicks);
            _ledger.SetColorOverride(key, "tool-equip", ToolCatalog.WhiteColor);
            return;
        }

        var white = _isWhiteMode();
        var max = white ? 12 : 8;
        var ticks = white
            ? Math.Min(max, (int)Math.Floor(Math.Max(0f, _critChance()) / 1f))
            : Math.Min(max, (int)Math.Floor(Math.Max(0f, _blockChance()) / 5f));
        var equipped = _isDiceEquipped();

        _ledger.SetMax(key, "tool-equip", max);
        _ledger.SetVisible(key, "tool-equip", equipped);
        _ledger.Set(key, "tool-equip", equipped ? ticks : 0);
        _ledger.SetColorOverride(key, "tool-equip", equipped && white ? ToolCatalog.WhiteColor : null);
    }
}
