using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Logging;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CrestsEvolve.GameInterop.BossSkills;

/// <summary>
/// boss 动画库捕获器。
/// 在进入 boss 场景（organ_01 / abyss_cocoon）时，从场景对象上捕获
/// tk2dSpriteAnimation（tk2dSpriteAnimator.Library），把需要的 clip 深拷贝缓存，
/// 供任意场景注入到玩家动画库使用 —— 不依赖 boss 场景常驻，也不动美术资源文件。
/// </summary>
public sealed class BossAnimSource : IDisposable
{
    private readonly ManualLogSource _log;
    private readonly Dictionary<string, List<tk2dSpriteAnimationClip>> _cache = new();
    private bool _hooked;

    public BossAnimSource(ManualLogSource log)
    {
        _log = log;
    }

    public void Hook()
    {
        if (_hooked) return;
        SceneManager.sceneLoaded += OnSceneLoaded;
        _hooked = true;
    }

    public void Dispose()
    {
        if (!_hooked) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        _hooked = false;
    }

    /// <summary>是否已捕获到指定 actor 的动画库。</summary>
    public bool Has(string actorKey) => _cache.ContainsKey(actorKey);

    /// <summary>取指定 actor 的某个动画 clip（未捕获/未找到返回 null）。</summary>
    public tk2dSpriteAnimationClip? GetClip(string actorKey, string clipName)
    {
        return _cache.TryGetValue(actorKey, out var clips)
            ? clips.FirstOrDefault(c => c != null && c.name == clipName)
            : null;
    }

    /// <summary>取指定 actor 的全部缓存 clip（注入器用）。</summary>
    public IEnumerable<tk2dSpriteAnimationClip> GetAllClips(string actorKey)
    {
        return _cache.TryGetValue(actorKey, out var clips)
            ? clips
            : Enumerable.Empty<tk2dSpriteAnimationClip>();
    }

    /// <summary>已缓存的 actor key 列表（调试用）。</summary>
    public IEnumerable<string> CachedActors => _cache.Keys;

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        try
        {
            switch (scene.name)
            {
                case "organ_01":
                    Capture(scene, BossSkillCatalog.Actors.Phantom);
                    break;
                case "abyss_cocoon":
                    Capture(scene, BossSkillCatalog.Actors.LostLace);
                    Capture(scene, BossSkillCatalog.Actors.LostLaceBody);
                    break;
            }
        }
        catch (Exception ex)
        {
            _log.LogWarning($"[BossSkills] capture failed in {scene.name}: {ex.Message}");
        }
    }

    private void Capture(Scene scene, string actorName)
    {
        if (_cache.ContainsKey(actorName)) return;
        var animator = FindAnimator(scene, actorName);
        if (animator?.Library == null || animator.Library.clips == null)
        {
            _log.LogInfo($"[BossSkills] {actorName} not found in {scene.name} (yet)");
            return;
        }
        // 深拷贝 clip（clip 为普通 class，可 new 拷贝；frames/spriteCollection 引用共享）
        var copies = animator.Library.clips
            .Where(c => c != null && !string.IsNullOrEmpty(c.name))
            .Select(c => new tk2dSpriteAnimationClip(c))
            .ToList();
        _cache[actorName] = copies;
        _log.LogInfo($"[BossSkills] captured {actorName}: {copies.Count} clips");
    }

    private static tk2dSpriteAnimator? FindAnimator(Scene scene, string actorName)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            var anim = root.GetComponentInChildren<tk2dSpriteAnimator>(true);
            if (anim != null && string.Equals(anim.gameObject.name, actorName, StringComparison.OrdinalIgnoreCase))
                return anim;
        }
        // 兜底：按名字搜（对象可能在场景根下不同层级）
        var go = GameObject.Find(actorName);
        return go?.GetComponent<tk2dSpriteAnimator>();
    }
}
