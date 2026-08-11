using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace CrestsEvolve.GameInterop.BossSkills;

/// <summary>
/// 把 boss 动画 clip 注入玩家（Hornet）动画库。
/// 注入点：HeroController.Awake Postfix（NeedleArts CopyAnims 同款挂点），由 ModBootstrap 显式 Patch。
/// 注入后必须重建 tk2dSpriteAnimation 的私有 lookup（BetterBeastCrest 反射模式），
/// 否则 Play("xxx") 找不到新 clip。
/// </summary>
public static class BossAnimInjector
{
    private static readonly FieldInfo IsValidField = AccessTools.Field(typeof(tk2dSpriteAnimation), "isValid");
    private static readonly FieldInfo LookupField = AccessTools.Field(typeof(tk2dSpriteAnimation), "lookup");
    private static readonly Type AnimationInfoType =
        typeof(tk2dSpriteAnimation).GetNestedType("AnimationInfo", BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("tk2dSpriteAnimation.AnimationInfo not found");

    private static ManualLogSource? _log;
    private static BossAnimSource? _source;
    private static readonly HashSet<string> _injected = new();

    /// <summary>由 ModBootstrap 装配（一次即可）。</summary>
    public static void Configure(ManualLogSource log, BossAnimSource source)
    {
        _log = log;
        _source = source;
    }

    public static void Postfix(HeroController __instance)
    {
        if (_source == null) return;
        try
        {
            var animator = __instance.AnimCtrl?.animator;
            var library = animator?.Library;
            if (animator == null || library == null) return;

            foreach (var actor in _source.CachedActors)
            {
                foreach (var actorClip in SnapshotClips(actor))
                {
                    InjectClip(library, actorClip);
                }
            }
        }
        catch (Exception ex)
        {
            _log?.LogWarning($"[BossSkills] inject failed: {ex.Message}");
        }
    }

    private static IEnumerable<tk2dSpriteAnimationClip> SnapshotClips(string actor)
    {
        // 从源库抓全部 clip（含未注册到 runtime 的），以 actor+name 去重
        return _source!.GetAllClips(actor);
    }

    private static void InjectClip(tk2dSpriteAnimation targetLib, tk2dSpriteAnimationClip clip)
    {
        var key = $"{clip.name}";
        if (!_injected.Add(key)) return;
        if (targetLib.GetClipByName(clip.name) != null) return; // 已存在，跳过

        var copy = new tk2dSpriteAnimationClip(clip) { name = clip.name };
        var newArray = new tk2dSpriteAnimationClip[targetLib.clips.Length + 1];
        Array.Copy(targetLib.clips, newArray, targetLib.clips.Length);
        newArray[^1] = copy;
        targetLib.clips = newArray;
        ReloadLookup(targetLib);
        _log?.LogInfo($"[BossSkills] injected clip '{clip.name}'");
    }

    /// <summary>重建 tk2dSpriteAnimation 内部 lookup（BetterBeastCrest 同款）。</summary>
    private static void ReloadLookup(tk2dSpriteAnimation lib)
    {
        var dictType = typeof(Dictionary<,>).MakeGenericType(typeof(string), AnimationInfoType);
        var newLookup = Activator.CreateInstance(dictType);
        LookupField.SetValue(lib, newLookup);
        IsValidField.SetValue(lib, false);
        lib.ValidateLookup();
    }
}
