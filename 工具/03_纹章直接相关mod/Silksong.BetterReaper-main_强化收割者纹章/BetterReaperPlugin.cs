using BepInEx;
using BepInEx.Logging;

using HarmonyLib;

namespace BetterReaper;

[BepInAutoPlugin(id: "dev.clazex.betterreaper")]
public sealed partial class BetterReaperPlugin : BaseUnityPlugin {
	public static BetterReaperPlugin Instance { get; private set; } = null!;

	internal static new ManualLogSource Logger { get; private set; } = null!;

	private static Harmony Harmony { get; } = new(Id);

	private void Awake() {
		Instance = this;
		Logger = base.Logger;

		Harmony.PatchAll(typeof(Patches));

		Logger.LogInfo($"Plugin {Name} ({Id}) v{Version} is loaded!");
	}

	private void OnDestroy() {
#if !DEBUG
		Logger.LogWarning("Unload called in release build");
#endif
		Harmony.UnpatchSelf();
		Logger.LogInfo($"Plugin {Name} has unloaded!");
	}


	internal static void ReaperReward(HeroController hc) {
		Logger.LogDebug("Giving reaper mode finishing reward");
		if (hc.playerData.health < hc.playerData.CurrentMaxHealth) {
			hc.AddHealth(1);
		} else {
			hc.AddSilk(Constants.SILK_PER_HEALTH, true);
		}
	}
}
