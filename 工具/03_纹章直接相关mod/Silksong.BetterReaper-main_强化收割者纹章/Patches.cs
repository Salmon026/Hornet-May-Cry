using System.Reflection.Emit;

using HarmonyLib;

using HutongGames.PlayMaker;

namespace BetterReaper;

internal static class Patches {
	[HarmonyPatch(typeof(HeroController), nameof(HeroController.Start))]
	[HarmonyWrapSafe]
	[HarmonyPostfix]
	private static void Setup(HeroController __instance) {
		Plugin.Logger.LogDebug("Setting up hero");

		// Buff stun damage
		HeroControllerConfig config = ToolItemManager.GetCrestByName("Reaper").HeroConfig;
		HeroController.ConfigGroup group = __instance.configs.First(i => i.Config == config);
		group.NormalSlashDamager.stunDamage *= Constants.STUN_DAMAGE_MULT;
		group.AlternateSlashDamager.stunDamage *= Constants.STUN_DAMAGE_MULT;
		group.UpSlashDamager.stunDamage *= Constants.STUN_DAMAGE_MULT;
		group.WallSlashDamager.stunDamage *= Constants.STUN_DAMAGE_MULT;

		Transform reaperAttacks = __instance.transform.Find("Attacks/Scythe");

		DamageEnemies downSlashDamager = reaperAttacks
			.Find("DownSlash New")
			.GetComponent<DamageEnemies>();
		group.WallSlashDamager.stunDamage *= Constants.STUN_DAMAGE_MULT_HEAVY;

		DamageEnemies dashSlashDamager = reaperAttacks
			.Find("DashUpper Slash")
			.GetComponent<DamageEnemies>();
		DamageEnemies dashSlashExtraDamager = reaperAttacks
			.Find("DashUpper Slash/Extra Damager")
			.GetComponent<DamageEnemies>();
		dashSlashExtraDamager.stunDamage *= Constants.STUN_DAMAGE_MULT_HEAVY;

		EnemyDamagerGroup chargeSlashGroup = __instance.transform
			.Find("Attacks/Charge Slash Scythe")
			.GetComponent<EnemyDamagerGroup>();
		foreach (DamageEnemies damager in chargeSlashGroup.damagers) {
			damager.stunDamage *= Constants.STUN_DAMAGE_MULT_HEAVY;
		}

		// Buff great slash scale
		chargeSlashGroup.transform.SetScale2D(Vector2.one * Constants.GREAT_SLASH_SCALE);

		// Buff silk orbs drop expectation
		Probability.ProbabilityInt[] drops = __instance.reaperBundleDrops;
		drops[0].Probability = Constants.BUNDLE_PROB_1;
		drops[1].Probability = Constants.BUNDLE_PROB_2;
		drops[2].Probability = Constants.BUNDLE_PROB_3;
	}

	[HarmonyPatch(typeof(ObjectPool), nameof(ObjectPool.AddSpawnedObject))]
	[HarmonyWrapSafe]
	[HarmonyPostfix]
	private static void AutoCollectSilkOrbs(GameObject obj, GameObject prefab) {
		if (prefab.name != "Reaper Silk Bundle") {
			return;
		}

		if (obj.GetComponent<SilkOrbEditMarker>() != null) {
			return;
		}

		Plugin.Logger.LogDebug("Modifying Reaper Silk Bundle");
		obj.AddComponent<SilkOrbEditMarker>();
		Fsm fsm = obj.LocateMyFSM("Control").Fsm;

		fsm.GetState("Get Silk").Actions[2].Enabled = false; // Camera Shake

		// Auto collect on disappear
		FsmState stateCollectable = fsm.GetState("Collectable");
		FsmTransition transition = stateCollectable
			.Transitions
			.First(i => i.EventName == "DISAPPEAR");
		transition.ToFsmState = fsm.GetState("Collect");
		transition.toState = transition.toFsmState.Name;

		// Auto collect on bind
		stateCollectable.Actions = [
			..stateCollectable.Actions,
			new ListenForBindComplete(FsmEvent.GetFsmEvent("REAP"))
		];
	}

	[HarmonyPatch(typeof(HeroController), nameof(HeroController.ResetReaperCrestState))]
	[HarmonyWrapSafe]
	[HarmonyPrefix]
	private static void ReaperExitAward(HeroController __instance) {
		HeroController.ReaperCrestStateInfo state = __instance.reaperState;
		if (state.IsInReaperMode && state.ReaperModeDurationLeft <= 0f) {
			Plugin.ReaperReward(__instance);
		}
	}

	[HarmonyPatch(typeof(HeroController), nameof(HeroController.BindCompleted))]
	[HarmonyWrapSafe]
	[HarmonyPrefix]
	private static void ReaperRestartAward(HeroController __instance) {
		ListenForBindComplete.NotifyAll();
		if (__instance.reaperState.IsInReaperMode) {
			Plugin.ReaperReward(__instance);
		}
	}

	[HarmonyPatch(typeof(HealthManager), nameof(HealthManager.TakeDamage))]
	[HarmonyWrapSafe]
	[HarmonyTranspiler]
	private static IEnumerable<CodeInstruction> ChangeFlingSpeed(IEnumerable<CodeInstruction> insts) => new CodeMatcher(insts)
		.MatchForward(
			false,
			new(OpCodes.Ldc_R4, 25f),
			new(OpCodes.Stfld, Info.OfField<FlingUtils.Config>(nameof(FlingUtils.Config.SpeedMin)))
		)
		.SetOperandAndAdvance(Constants.FLING_SPEED_MIN)
		.MatchForward(
			false,
			new(OpCodes.Ldc_R4, 50f),
			new(OpCodes.Stfld, Info.OfField<FlingUtils.Config>(nameof(FlingUtils.Config.SpeedMax)))
		)
		.SetOperandAndAdvance(Constants.FLING_SPEED_MAX)
		.InstructionEnumeration();

	[HarmonyPatch(typeof(HeroController), nameof(HeroController.TakeDamage))]
	[HarmonyWrapSafe]
	[HarmonyTranspiler]
	private static IEnumerable<CodeInstruction> RemoveReaperReset(IEnumerable<CodeInstruction> insts, ILGenerator generator) => new CodeMatcher(insts, generator)
		.MatchForward( // Remove reset call, do it in PD.TakeHealth
			false,
			new(OpCodes.Ldarg_0),
			new(OpCodes.Call, Info.OfMethod<HeroController>(nameof(HeroController.ResetReaperCrestState)))
		)
		.RemoveInstructions(2)
		.InstructionEnumeration();

	[HarmonyPatch(typeof(PlayerData), nameof(PlayerData.TakeHealth))]
	[HarmonyWrapSafe]
	[HarmonyPrefix]
	private static void ResetReaperOnActualDamage(PlayerData __instance, ref int amount) {
		HeroController hc = HeroController.instance;
		if (!hc.ReaperState.IsInReaperMode) {
			return;
		}

		int reduction = Math.Min(__instance.silk / Constants.SILK_PER_HEALTH, amount);
		hc.TakeSilk(reduction * Constants.SILK_PER_HEALTH);
		amount -= reduction;
		Plugin.Logger.LogDebug($"Reaper mode reducing damage by {reduction} to {amount}");

		if (amount > 0) {
			// This is removed from HC.TakeDamage above
			// We add it back here to be called when actually get damaged
			Plugin.Logger.LogDebug("Resetting reaper mode");
			hc.ResetReaperCrestState();
		} else {
			Plugin.Logger.LogDebug("Exempted reaper mode reset");
		}
	}
}
