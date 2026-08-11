using System;

namespace CrestsEvolve.GameInterop.BossSkills;

/// <summary>
/// 静态 bridge（项目惯例：GameInterop 补丁与外部消费方之间的惰性桥）。
/// 默认 inert；由 ModBootstrap 装配后，输入/UI/被动系统可直接调用。
/// </summary>
public static class BossSkillBridge
{
    /// <summary>释放技能（输入绑定等调用）。返回是否成功开始。</summary>
    public static Func<string, bool> TryRelease { get; set; } = _ => false;

    /// <summary>当前正在释放的技能 Id。</summary>
    public static Func<string?> ActiveSkillId { get; set; } = () => null;

    /// <summary>中断当前技能。</summary>
    public static Action Cancel { get; set; } = () => { };

    /// <summary>动画库是否已捕获到某 actor（调试/UI 提示用）。</summary>
    public static Func<string, bool> HasActorAnims { get; set; } = _ => false;
}
