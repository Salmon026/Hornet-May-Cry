using System;
using System.Reflection;
using BepInEx.Logging;
using CrestsEvolve.GameInterop.Binding;
using GlobalEnums;
using UnityEngine;

namespace CrestsEvolve.GameInterop;

/// <summary>
/// 玩家周围燃爆投放（REA-001/REA-006/007 共用）：OverlapCircleAll 找敌人，
/// 调用公开 HealthManager.Hit(HitInstance)（E1 反编译；模式参考 CharmsEvolve
/// CriticalSlashSystem 的公开入口 Prefix 思路，未复制其代码）。
/// 构造 HitInstance 为 AttackType.Explosion 的玩家伤害。
/// 绑定未解析或调用失败时返回 false（驱动只清空层数并记日志，不阻塞玩法）。
/// </summary>
public sealed class PlayerExplosionSpawner
{
    private readonly ManualLogSource _log;
    private readonly MethodInfo? _hit;
    private bool _warned;

    public PlayerExplosionSpawner(ManualLogSource log, DynamicPatchResolver resolver)
    {
        _log = log;
        _hit = resolver.Resolve("player.explosion.apply") as MethodInfo;
        if (_hit == null)
        {
            _log.LogWarning("[Explosion] HealthManager.Hit(HitInstance) unresolved; explosions are log-only.");
        }
    }

    public bool Spawn(double damage, float radius)
    {
        var hero = HeroController.instance;
        if (hero == null) return false;
        return SpawnAt(damage, radius, hero.transform.position);
    }

    /// <summary>在指定世界坐标生成玩家燃爆（REA-024 暴击燃爆用）。</summary>
    public bool SpawnAt(double damage, float radius, Vector3 position)
    {
        if (_hit == null || damage <= 0) return false;
        try
        {
            var hero = HeroController.instance;
            if (hero == null) return false;
            var colliders = Physics2D.OverlapCircleAll(new Vector2(position.x, position.y), radius);
            var spawned = false;
            foreach (var collider in colliders)
            {
                if (collider == null) continue;
                var health = collider.GetComponentInParent<HealthManager>();
                if (health == null || health.gameObject == hero.gameObject) continue;
                var hit = new HitInstance
                {
                    Source = hero.gameObject,
                    AttackType = AttackTypes.Explosion,
                    DamageDealt = (int)Math.Round(damage),
                    IsHeroDamage = true,
                    IsFirstHit = true,
                    DamageScalingLevel = 1,
                    MagnitudeMultiplier = 1f,
                    Multiplier = 1f,
                };
                _hit.Invoke(health, new object[] { hit });
                spawned = true;
            }
            return spawned;
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
            return false;
        }
    }

    private void WarnOnce(Exception ex)
    {
        if (_warned) return;
        _warned = true;
        _log.LogWarning($"[Explosion] spawn failed ({ex.GetType().Name}: {ex.Message}); suppressing further warnings.");
    }
}
