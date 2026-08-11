// 来源程序集: Hollow Knight Silksong_Data\Managed\Assembly-CSharp.dll
// MVID: d16b7df8836a4f5694711c32983a4eee
// 程序集 SHA-256: 70713BB2B1F1B0C4C6B7007FA6A8446CF79818CB5E308C48C094C4D1DE7114BB
// 工具: DecompilerServer 1.3.7.0 (MCP) via tools/decompiler_mcp_client.py
// 日期: 2026-08-11
// 说明: 本文件为 MCP 反编译摘录，用于 Key 查证，不进入发布包。

// HeroController.WarriorCrestStateInfo 字段:

//   public Boolean IsInRageMode IsInRageMode;  // memberId d16b7df8836a4f5694711c32983a4eee:04008583:F
//   public Int32 LastHealAttack LastHealAttack;  // memberId d16b7df8836a4f5694711c32983a4eee:04008587:F
//   public Single RageEffectTimeLeft RageEffectTimeLeft;  // memberId d16b7df8836a4f5694711c32983a4eee:04008584:F
//   public Single RageHealTimeLeft RageHealTimeLeft;  // memberId d16b7df8836a4f5694711c32983a4eee:04008585:F
//   public Int32 RageModeHealCount RageModeHealCount;  // memberId d16b7df8836a4f5694711c32983a4eee:04008586:F

// ===== BindCompleted（狂暴进入） =====

using GlobalSettings;

public void BindCompleted()
{
	if (Gameplay.WarriorCrest.IsEquipped)
	{
		if (!warriorState.IsInRageMode)
		{
			AddFrost(-15f);
			StatusVignette.AddStatus(StatusVignette.StatusTypes.InRageMode);
		}
		warriorState = default(WarriorCrestStateInfo);
		warriorState.IsInRageMode = true;
		warriorState.RageEffectTimeLeft = Gameplay.WarriorRageDuration;
		warriorState.RageHealTimeLeft = Gameplay.WarriorRageDuration + Gameplay.WarriorRageGraceTime;
		RestartWarriorRageEffect();
		BrightnessEffect component = gm.cameraCtrl.GetComponent<BrightnessEffect>();
		component.ExtraEffectFadeTo(1.15f, 1.15f, 0f, 0f);
		component.ExtraEffectFadeTo(1f, 1f, 2f, 0.3f);
		EventRegister.SendEvent(EventRegisterEvents.WarriorRageStarted);
	}
	if (Gameplay.ReaperCrest.IsEquipped)
	{
		reaperState.IsInReaperMode = true;
		reaperState.ReaperModeDurationLeft = Gameplay.ReaperModeDuration;
		if ((bool)reaperModeEffect)
		{
			reaperModeEffect.gameObject.SetActive(value: false);
			reaperModeEffect.gameObject.SetActive(value: true);
		}
	}
}


// ===== ResetWarriorCrestState =====

private void ResetWarriorCrestState()
{
	ResetWarriorRageEffect();
	warriorState = default(WarriorCrestStateInfo);
}


// ===== ResetWarriorRageEffect =====

private void ResetWarriorRageEffect()
{
	bool isInRageMode = warriorState.IsInRageMode;
	if (isInRageMode && (bool)rageModeEffect)
	{
		rageModeEffect.Fade();
	}
	if (isInRageMode)
	{
		StatusVignette.RemoveStatus(StatusVignette.StatusTypes.InRageMode);
		EventRegister.SendEvent(EventRegisterEvents.WarriorRageEnded);
	}
}


// ===== GetRageModeHealCap =====

using GlobalSettings;

public int GetRageModeHealCap()
{
	if (Gameplay.MultibindTool.IsEquipped)
	{
		return 4;
	}
	return 3;
}


// ===== NailHitEnemy（狂暴命中回血/配额） =====

using System.Collections.Generic;
using GlobalSettings;
using UnityEngine;

public void NailHitEnemy(HealthManager enemyHealth, HitInstance hitInstance)
{
	if (cState.isMaggoted)
	{
		return;
	}
	if (hitInstance.RageHit)
	{
		if (enemyHealth.ShouldIgnore(HealthManager.IgnoreFlags.RageHeal) || (warriorState.LastHealAttack == cState.attackCount && hitInstance.IsFirstHit))
		{
			return;
		}
		warriorState.LastHealAttack = cState.attackCount;
		if (warriorState.RageModeHealCount < GetRageModeHealCap() && playerData.health < playerData.CurrentMaxHealth)
		{
			int num = warriorState.RageModeHealCount;
			warriorState.RageModeHealCount++;
			AddHealth(1);
			Effects.RageHitHealthEffectPrefab.Spawn(enemyHealth.transform.position);
			spriteFlash.flashFocusHeal();
			RestartWarriorRageEffect();
			IReadOnlyList<float> warriorRageHitAddTimePerHit = Gameplay.WarriorRageHitAddTimePerHit;
			if (num >= warriorRageHitAddTimePerHit.Count)
			{
				num = warriorRageHitAddTimePerHit.Count - 1;
			}
			float num2 = warriorRageHitAddTimePerHit[num];
			if (!(num2 <= Mathf.Epsilon))
			{
				warriorState.RageEffectTimeLeft += num2;
				warriorState.RageHealTimeLeft += num2;
			}
		}
	}
	else if ((Gameplay.HunterCrest2.IsEquipped || Gameplay.HunterCrest3.IsEquipped) && hitInstance.SilkGeneration != HitSilkGeneration.None && !enemyHealth.DoNotGiveSilk)
	{
		hunterUpgState.CurrentMeterHits++;
	}
}


