using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace CrestsEvolve.GameInterop;

/// <summary>
/// 定位原版工具行容器（Hud Canvas/Tool Icons）。
/// 支持配置的完整场景路径、HUD 根相对路径、Bind Orb 相对路径，以及自动搜索。
/// </summary>
public static class ToolRowLocator
{
    public static Transform? Resolve(string? configuredPath, Transform bindOrbFrame)
    {
        if (!string.IsNullOrWhiteSpace(configuredPath) && configuredPath != "auto")
        {
            var configured = ResolvePath(configuredPath, bindOrbFrame);
            if (configured != null) return configured;
        }
        return FindVanillaToolRow(bindOrbFrame);
    }

    private static Transform? ResolvePath(string path, Transform bindOrbFrame)
    {
        var root = bindOrbFrame != null ? bindOrbFrame.root : null;
        if (root != null)
        {
            var found = root.Find(path);
            if (found != null) return found;
        }
        var sceneObject = GameObject.Find(path);
        if (sceneObject != null) return sceneObject.transform;
        return bindOrbFrame != null ? bindOrbFrame.Find(path) : null;
    }

    private static Transform? FindVanillaToolRow(Transform bindOrbFrame)
    {
        if (bindOrbFrame == null) return null;
        var candidates = new List<Transform>();
        var current = bindOrbFrame;
        for (var level = 0; current != null && level < 8; level++, current = current.parent)
        {
            CollectToolCandidates(current, candidates, 0, 3);
        }

        Transform? best = null;
        var bestScore = -1;
        foreach (var candidate in candidates)
        {
            var score = ScoreToolRow(candidate);
            if (score > bestScore)
            {
                bestScore = score;
                best = candidate;
            }
        }
        return best;
    }

    private static void CollectToolCandidates(Transform parent, List<Transform> candidates, int depth, int maxDepth)
    {
        if (depth > maxDepth) return;
        foreach (Transform child in parent)
        {
            if (child.GetComponent<ToolHudIcon>() != null ||
                child.name.IndexOf("Tool", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                candidates.Add(child);
            }
            CollectToolCandidates(child, candidates, depth + 1, maxDepth);
        }
    }

    private static int ScoreToolRow(Transform candidate)
    {
        var score = 0;
        if (candidate.GetComponent<ToolHudIcon>() != null) score += 100;
        if (candidate.name.IndexOf("Tool", StringComparison.OrdinalIgnoreCase) >= 0) score += 20;
        if (candidate.name.IndexOf("Icons", StringComparison.OrdinalIgnoreCase) >= 0) score += 30;
        var childToolIcons = 0;
        foreach (Transform child in candidate)
        {
            if (child.GetComponent<ToolHudIcon>() != null)
            {
                score += 50;
                childToolIcons++;
            }
            if (child.GetComponent<SpriteRenderer>() != null || child.GetComponent<Image>() != null) score += 1;
        }
        if (childToolIcons > 0 && candidate.GetComponent<ToolHudIcon>() == null) score += 40;
        return score;
    }
}
