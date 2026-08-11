using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrestsEvolve.GameInterop;

/// <summary>
/// WIT-022 范围部分：女巫普通亡怒期间把缚丝回血技能（Witch Bind）命中框本地缩放 ×1.5。
/// 对象识别沿用“Damager/Tendril”子对象启发式（U，行为参考 CrestOptimizer，代码自行实现）：
/// 缓存每个命中框原始 localScale，退出亡怒/卸下亡者之怒/换纹章时还原。
/// </summary>
public sealed class WitchBindRangeScaler : MonoBehaviour
{
    private readonly Dictionary<Transform, Vector3> _originals = new();
    private bool _wasActive;

    private void LateUpdate()
    {
        var active = WitchRageBridge.IsActive() && WitchRageBridge.ScaleBindRange();
        if (!active)
        {
            if (_wasActive)
            {
                RestoreAll();
                _wasActive = false;
            }
            return;
        }

        _wasActive = true;
        var hero = HeroController.instance;
        if (hero == null) return;

        var witchBind = FindWitchBind(hero);
        if (witchBind == null) return;

        var multiplier = (float)WitchRageBridge.BindRangeMultiplier();
        if (multiplier <= 0f) return;

        foreach (var child in witchBind)
        {
            var transform = child as Transform;
            if (transform == null) continue;
            var name = transform.name;
            if (name.IndexOf("Damager", StringComparison.OrdinalIgnoreCase) < 0
                && name.IndexOf("Tendril", StringComparison.OrdinalIgnoreCase) < 0)
            {
                continue;
            }

            if (!_originals.TryGetValue(transform, out var original))
            {
                original = transform.localScale;
                _originals.Add(transform, original);
            }
            transform.localScale = new Vector3(
                original.x * multiplier,
                original.y * multiplier,
                original.z * multiplier);
        }
    }

    private static Transform? FindWitchBind(HeroController hero)
    {
        foreach (Transform child in hero.transform)
        {
            if (string.Equals(child.name, "Witch Bind", StringComparison.OrdinalIgnoreCase))
            {
                return child;
            }
        }

        var found = GameObject.Find("Witch Bind");
        return found != null ? found.transform : null;
    }

    private void RestoreAll()
    {
        foreach (var pair in _originals)
        {
            if (pair.Key == null) continue; // Unity 已销毁对象
            pair.Key.localScale = pair.Value;
        }
        _originals.Clear();
    }
}
