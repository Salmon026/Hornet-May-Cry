using System;
using System.Collections.Generic;
using CrestsEvolve.Features.Tools;
using HarmonyLib;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// 白色工具显示名/描述兜底：即使未安装 I18N，也让
/// Language.Get(key, "Mods.local.crestsevolve") 返回内置文案（艾欧尼亚 + 5 个白工具）。
/// </summary>
public static class WhiteToolTextPatch
{
    private static readonly Dictionary<string, string> _texts = new(StringComparer.OrdinalIgnoreCase);

    public static void Configure()
    {
        foreach (var entry in IoniaDescription.Entries)
        {
            _texts[$"{entry.Sheet}|{entry.Key}"] = entry.Text;
        }
    }

    public static bool Prefix(string key, string sheetTitle, ref string __result)
    {
        if (_texts.Count == 0) return true;
        if (_texts.TryGetValue($"{sheetTitle}|{key}", out var text))
        {
            __result = text;
            return false;
        }
        return true;
    }
}
