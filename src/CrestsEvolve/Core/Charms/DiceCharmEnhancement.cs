using System;
using CrestsEvolve.Core.Balance;
using CrestsEvolve.Core.Combat;
using CrestsEvolve.Core.Random;

namespace CrestsEvolve.Core.Charms;

/// <summary>
/// 骰子护符增强样例（HUN-030）：按护符等级提供暴击率，强化状态额外加成。
/// 等级 1/2/3 = 3%/5%/7%；强化加成 +1%/+2%（L1/L2，L3 沿用 +2%，待实测确认）。
/// </summary>
public sealed class DiceCharmEnhancement : ICharmEnhancement
{
    public const string DiceCharmId = "dice";

    private readonly Func<int> _levelProvider;
    private readonly Func<bool> _enhancedProvider;
    private readonly HunterBalanceOptions _balance;
    private readonly DamagePipeline _pipeline;
    private readonly IRandom _random;
    private CritChanceModifier? _modifier;
    private bool _applied;

    public DiceCharmEnhancement(
        Func<int> levelProvider,
        Func<bool> enhancedProvider,
        HunterBalanceOptions balance,
        DamagePipeline pipeline,
        IRandom random)
    {
        _levelProvider = levelProvider ?? throw new ArgumentNullException(nameof(levelProvider));
        _enhancedProvider = enhancedProvider ?? throw new ArgumentNullException(nameof(enhancedProvider));
        _balance = balance ?? throw new ArgumentNullException(nameof(balance));
        _pipeline = pipeline ?? throw new ArgumentNullException(nameof(pipeline));
        _random = random ?? throw new ArgumentNullException(nameof(random));
    }

    public string CharmId => DiceCharmId;

    public void Apply(ICharmEnhancementContext context)
    {
        if (_applied) return;
        _applied = true;
        _modifier = new CritChanceModifier("charm.dice.crit", 1000, ComputeChance, _random);
        _pipeline.Register(_modifier);
    }

    public void Revert(ICharmEnhancementContext context)
    {
        if (!_applied) return;
        _applied = false;
        if (_modifier != null)
        {
            _pipeline.Unregister(_modifier.Id);
            _modifier = null;
        }
    }

    private double ComputeChance()
    {
        var level = Math.Clamp(_levelProvider(), 1, 3);
        var baseChance = level switch
        {
            1 => _balance.DiceCritChanceL1,
            2 => _balance.DiceCritChanceL2,
            _ => _balance.DiceCritChanceL3,
        };

        if (!_enhancedProvider()) return Math.Clamp(baseChance, 0, 1);

        var bonus = level switch
        {
            1 => _balance.EnhancedDiceCritBonusL1,
            _ => _balance.EnhancedDiceCritBonusL2,
        };
        return Math.Clamp(baseChance + bonus, 0, 1);
    }
}
