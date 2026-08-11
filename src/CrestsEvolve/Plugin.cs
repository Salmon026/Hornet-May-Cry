using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using CrestsEvolve.Bootstrap;

namespace CrestsEvolve;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
[BepInDependency("org.silksong-modding.fsmutil")]
public sealed class Plugin : BaseUnityPlugin
{
    public const string PluginGuid = "local.crestsevolve";
    public const string PluginName = "CrestsEvolve";
    public const string PluginVersion = "0.1.0";

    private Harmony? _harmony;
    private ModBootstrap? _bootstrap;

    private void Awake()
    {
        _harmony = new Harmony(PluginGuid);
        _bootstrap = new ModBootstrap(Logger, Config, _harmony);
        _bootstrap.Start();
    }

    private void OnDestroy()
    {
        try
        {
            _bootstrap?.Dispose();
        }
        finally
        {
            _harmony?.UnpatchSelf();
        }
    }
}
