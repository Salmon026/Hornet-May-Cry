using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Logging;
using Newtonsoft.Json;

namespace CrestsEvolve.GameInterop.Binding;

public sealed class GameBindingConfig
{
    public Dictionary<string, MethodBindingSpec> Methods { get; set; } = new(StringComparer.Ordinal);
    public Dictionary<string, FieldBindingSpec> Fields { get; set; } = new(StringComparer.Ordinal);
    public Dictionary<string, string[]> Assets { get; set; } = new(StringComparer.Ordinal);

    public static GameBindingConfig LoadOrCreate(ManualLogSource log)
    {
        var path = Path.Combine(Paths.ConfigPath, "CrestsEvolve", "game-bindings.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        if (!File.Exists(path))
        {
            var seed = new GameBindingConfig();
            File.WriteAllText(path, JsonConvert.SerializeObject(seed, Formatting.Indented));
            log.LogWarning($"Created empty binding file: {path}");
            return seed;
        }

        try
        {
            return JsonConvert.DeserializeObject<GameBindingConfig>(File.ReadAllText(path)) ?? new GameBindingConfig();
        }
        catch (Exception ex)
        {
            log.LogError($"Failed to parse game bindings: {ex}");
            return new GameBindingConfig();
        }
    }
}

public sealed class MethodBindingSpec
{
    public string[] AssemblyCandidates { get; set; } = Array.Empty<string>();
    public string[] TypeCandidates { get; set; } = Array.Empty<string>();
    public string[] MethodCandidates { get; set; } = Array.Empty<string>();
    public string[] ParameterTypeNames { get; set; } = Array.Empty<string>();
    public string? ReturnTypeName { get; set; }
    public bool Required { get; set; }
}

public sealed class FieldBindingSpec
{
    public string[] AssemblyCandidates { get; set; } = Array.Empty<string>();
    public string[] TypeCandidates { get; set; } = Array.Empty<string>();
    public string[] FieldCandidates { get; set; } = Array.Empty<string>();
    public bool Required { get; set; }
}
