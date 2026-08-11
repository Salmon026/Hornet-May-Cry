using System;
using System.Collections.Generic;
using BepInEx.Logging;
using UnityEngine;

namespace CrestsEvolve.GameInterop.BossSkills;

/// <summary>
/// 技能释放上下文：一次释放期间传给攻击/完成回调的数据。
/// </summary>
public sealed class BossSkillContext
{
    /// <summary>正在播放的动画 clip。</summary>
    public tk2dSpriteAnimationClip Clip { get; init; } = null!;

    /// <summary>玩家动画控制器。</summary>
    public tk2dSpriteAnimator? Animator { get; init; }

    /// <summary>当前 HeroController（攻击判定等需要）。</summary>
    public HeroController? Hero { get; init; }

    /// <summary>释放时锁定的朝向（1=右，-1=左）。</summary>
    public int Facing { get; init; } = 1;
}

/// <summary>
/// 玩家侧 boss 技能执行器（状态机骨架）。
/// 机制与 boss FSM 等价：播放动画(clip) → AnimationCompleted → 攻击判定/特效/收招。
/// 具体效果（伤害数值、攻击对象、特效、绑定输入）由上层按需填写，本类只负责时序。
/// </summary>
public sealed class BossSkillRuntime
{
    private readonly ManualLogSource _log;

    /// <summary>技能定义。</summary>
    public sealed class BossSkill
    {
        public string Id { get; init; } = string.Empty;
        public string ActorKey { get; init; } = string.Empty;
        public string ClipName { get; init; } = string.Empty;
        /// <summary>注入到玩家库后的名字（默认与 ClipName 相同）。</summary>
        public string TargetClipName => ClipName;
        /// <summary>播放完成后的攻击/特效动作（用户按需填写）。</summary>
        public Action<BossSkillContext>? OnHit { get; init; }
        /// <summary>整段技能结束（收招完成）。</summary>
        public Action<BossSkillContext>? OnCompleted { get; init; }
        /// <summary>是否循环播放（如 Idle/蓄力）。</summary>
        public bool Loop { get; init; }
    }

    private readonly Dictionary<string, BossSkill> _skills = new();
    private tk2dSpriteAnimator.AnimationCompletedDelegate? _pendingComplete;
    private BossSkill? _active;
    private bool _releasing;

    public BossSkillRuntime(ManualLogSource log)
    {
        _log = log;
    }

    /// <summary>注册技能（Id 唯一，重复注册覆盖）。</summary>
    public void Register(BossSkill skill)
    {
        _skills[skill.Id] = skill;
    }

    /// <summary>是否已注册。</summary>
    public bool Has(string skillId) => _skills.ContainsKey(skillId);

    /// <summary>当前正在释放的技能 Id（无则 null）。</summary>
    public string? ActiveSkillId => _active?.Id;

    /// <summary>
    /// 释放技能：在玩家动画库播放目标 clip，完成后触发 OnHit → OnCompleted。
    /// 未注入动画 / 玩家不可用 / 技能未注册时返回 false。
    /// </summary>
    public bool TryRelease(string skillId)
    {
        if (_releasing || _active != null) return false;
        if (!_skills.TryGetValue(skillId, out var skill)) return false;

        var hero = HeroController.instance;
        var animator = hero?.AnimCtrl?.animator;
        var library = animator?.Library;
        if (hero == null || animator == null || library == null) return false;

        var clip = library.GetClipByName(skill.TargetClipName);
        if (clip == null)
        {
            _log.LogWarning($"[BossSkills] clip '{skill.TargetClipName}' not injected yet (visit boss scene first)");
            return false;
        }

        _releasing = true;
        _active = skill;
        try
        {
            if (_pendingComplete != null) animator.AnimationCompletedEvent -= _pendingComplete;
            _pendingComplete = (a, c) =>
            {
                if (_active != skill) return;
                try
                {
                    var ctx = new BossSkillContext
                    {
                        Clip = c,
                        Animator = a,
                        Hero = hero,
                        Facing = hero.transform.localScale.x >= 0 ? 1 : -1,
                    };
                    skill.OnHit?.Invoke(ctx);
                    skill.OnCompleted?.Invoke(ctx);
                }
                finally
                {
                    _active = null;
                }
            };
            animator.AnimationCompletedEvent += _pendingComplete;
            animator.Play(clip); // Loop 由 clip.wrapMode 决定
            _log.LogInfo($"[BossSkills] release '{skillId}' clip '{clip.name}'");
            return true;
        }
        catch (Exception ex)
        {
            _log.LogWarning($"[BossSkills] release '{skillId}' failed: {ex.Message}");
            if (_pendingComplete != null) animator.AnimationCompletedEvent -= _pendingComplete;
            _pendingComplete = null;
            _active = null;
            return false;
        }
        finally
        {
            _releasing = false;
        }
    }

    /// <summary>中断当前技能（清事件，不触发回调）。</summary>
    public void Cancel()
    {
        if (_active == null) return;
        try
        {
            if (HeroController.instance?.AnimCtrl?.animator is { } a && _pendingComplete != null)
                a.AnimationCompletedEvent -= _pendingComplete;
        }
        catch
        {
            // ignore
        }
        finally
        {
            _pendingComplete = null;
            _active = null;
        }
    }
}
