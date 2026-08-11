using System;
using System.Reflection;
using BepInEx.Logging;
using CrestsEvolve.Core.Health;
using HutongGames.PlayMaker;
using UnityEngine;

namespace CrestsEvolve.GameInterop;

/// <summary>
/// 红/绿血染色（SYS-HEALTH-001，0.35.x 方案）：直接染原版 Blue Health 面罩，不再克隆。
/// 野兽=红、女巫=绿、其他=原版蓝；紫血（blue_health_display.Is Poison=true）跳过染色。
/// 新面罩由 BlueHealth.MarkActive/CheckPoison Postfix 即时染色；换纹章/切场景由 RefreshAll 全量重染。
/// </summary>
public static class BlueHealthTintBridge
{
    public const string PoisonVariableName = "Is Poison";

    private static readonly Color RedColor = new(0.78f, 0.16f, 0.16f, 1f);
    private static readonly Color GreenColor = new(0.28f, 0.78f, 0.36f, 1f);

    public static Func<string>? CurrentCrestId;

    private static ManualLogSource? _log;
    private static bool _warned;

    public static void Configure(ManualLogSource log)
    {
        _log = log;
        _warned = false;
    }

    public static void MarkActivePostfix(BlueHealth __instance) => ApplyTint(__instance);

    public static void CheckPoisonPostfix(BlueHealth __instance) => ApplyTint(__instance);

    /// <summary>换纹章/切场景后重染当前所有真实蓝血面罩。</summary>
    public static void RefreshAll()
    {
        try
        {
            foreach (var mask in Resources.FindObjectsOfTypeAll<BlueHealth>())
            {
                if (mask == null || mask.gameObject == null || !mask.gameObject.scene.IsValid()) continue;
                ApplyTint(mask);
            }
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
    }

    private static void ApplyTint(BlueHealth mask)
    {
        try
        {
            var crest = CurrentCrestId?.Invoke() ?? string.Empty;
            var kind = BlueHealthTintResolver.Resolve(crest, IsPoison(mask));
            Color? tint = kind switch
            {
                BlueHealthTintKind.Red => RedColor,
                BlueHealthTintKind.Green => GreenColor,
                _ => null,
            };
            ApplyToSprite(mask, tint);
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
    }

    private static bool IsPoison(BlueHealth mask)
    {
        foreach (var fsm in mask.GetComponents<PlayMakerFSM>())
        {
            if (fsm == null || fsm.FsmVariables == null) continue;
            var poison = fsm.FsmVariables.FindFsmBool(PoisonVariableName);
            if (poison != null && poison.Value) return true;
        }
        return false;
    }

    private static void ApplyToSprite(BlueHealth mask, Color? tint)
    {
        var tk2dSprite = FindTk2dSprite(mask);
        if (tk2dSprite != null)
        {
            SetTk2dColor(tk2dSprite, tint);
            return;
        }

        var spriteRenderer = mask.GetComponentInChildren<SpriteRenderer>(true);
        if (spriteRenderer != null)
        {
            spriteRenderer.color = tint ?? Color.white;
        }
    }

    private static object? FindTk2dSprite(BlueHealth mask)
    {
        foreach (var component in mask.GetComponentsInChildren<Component>(true))
        {
            var typeName = component.GetType().Name;
            if (typeName == "tk2dSpriteAnimator")
            {
                var spriteProperty = component.GetType().GetProperty("Sprite");
                if (spriteProperty != null)
                {
                    var animSprite = spriteProperty.GetValue(component);
                    if (animSprite != null) return animSprite;
                }
            }
            else if (typeName == "tk2dSprite")
            {
                return component;
            }
        }
        return null;
    }

    private static void SetTk2dColor(object sprite, Color? tint)
    {
        var type = sprite.GetType();
        var colorProperty = type.GetProperty("color", BindingFlags.Public | BindingFlags.Instance);
        if (colorProperty == null) return;

        colorProperty.SetValue(sprite, tint ?? Color.white);
        var keywordMethod = tint.HasValue
            ? type.GetMethod("EnableKeyword", BindingFlags.Public | BindingFlags.Instance)
            : type.GetMethod("DisableKeyword", BindingFlags.Public | BindingFlags.Instance);
        keywordMethod?.Invoke(sprite, new object[] { "RECOLOUR" });
    }

    private static void WarnOnce(Exception ex)
    {
        if (_warned) return;
        _warned = true;
        _log?.LogWarning($"[BlueHealthTint] {ex.GetType().Name}: {ex.Message}");
    }
}
