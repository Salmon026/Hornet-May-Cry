// 来源程序集: Hollow Knight Silksong_Data\Managed\Assembly-CSharp.dll
// MVID: d16b7df8836a4f5694711c32983a4eee
// 程序集 SHA-256: 70713BB2B1F1B0C4C6B7007FA6A8446CF79818CB5E308C48C094C4D1DE7114BB
// 工具: DecompilerServer 1.3.7.0 (MCP) via tools/decompiler_mcp_client.py
// 日期: 2026-08-11
// 说明: 本文件为 MCP 反编译摘录，用于 Key 查证，不进入发布包。

// ===== Gameplay.fracturedMaskTool 字段 =====

using UnityEngine;

[SerializeField]
private ToolItem fracturedMaskTool;


// ===== Gameplay.FracturedMaskTool 属性 =====

public static ToolItem FracturedMaskTool => Get().fracturedMaskTool;


// ===== PlayerData.TakeHealth =====

using GlobalSettings;

public void TakeHealth(int amount, bool hasBlueHealth, bool allowFracturedMaskBreak)
{
	if (amount > 0 && health == maxHealth && health != CurrentMaxHealth)
	{
		health = CurrentMaxHealth;
	}
	damagedBlue = hasBlueHealth;
	if (!damagedBlue)
	{
		damagedPurple = false;
	}
	if (healthBlue > 0)
	{
		int num = amount - healthBlue;
		damagedBlue = true;
		damagedPurple = false;
		if (damagedBlue)
		{
			EventRegister.SendEvent("PURPLE HEALTH CHECK");
		}
		healthBlue -= amount;
		if (healthBlue < 0)
		{
			healthBlue = 0;
		}
		if (num > 0)
		{
			TakeHealth(num, hasBlueHealth: true, allowFracturedMaskBreak);
		}
		return;
	}
	int num2 = health - amount;
	ToolItem fracturedMaskTool = Gameplay.FracturedMaskTool;
	if (num2 <= 0 && (bool)fracturedMaskTool && fracturedMaskTool.IsEquipped && fracturedMaskTool.SavedData.AmountLeft > 0)
	{
		if (allowFracturedMaskBreak)
		{
			ToolItemsData.Data savedData = fracturedMaskTool.SavedData;
			savedData.AmountLeft = 0;
			fracturedMaskTool.SavedData = savedData;
		}
		amount = health - 1;
	}
	if (health - amount <= 0)
	{
		health = ((CheatManager.Invincibility == CheatManager.InvincibilityStates.PreventDeath) ? 1 : 0);
	}
	else
	{
		health -= amount;
	}
}


// ===== HeroController.TakeQuickDamage =====

using UnityEngine;

public void TakeQuickDamage(int damageAmount, bool playEffects, bool allowFracturedMaskBreak)
{
	if (Time.timeAsDouble - lastHazardRespawnTime <= 0.5)
	{
		lastHazardRespawnTime = Time.timeAsDouble + 1.0;
		Debug.LogError("<b>Possible hazard death loop</b>, canceling quick damage.", this);
	}
	else
	{
		DoSpecialDamage(damageAmount, playEffects, "DAMAGE", canDie: false, allowFracturedMaskBreak, justTakeHealth: false, isFrostDamage: false);
	}
}


// ===== HeroController.DoSpecialDamage =====

using GlobalEnums;
using GlobalSettings;
using UnityEngine;

private void DoSpecialDamage(int damageAmount, bool playEffects, string damageEvent, bool canDie, bool allowFracturedMaskBreak, bool justTakeHealth, bool isFrostDamage)
{
	bool num = !takeNoDamage && CheatManager.Invincibility == CheatManager.InvincibilityStates.Off && ToolItemManager.ActiveState != ToolsActiveStates.Cutscene && !cState.transitioning;
	DoMossToolHit();
	if (num)
	{
		if (!isFrostDamage)
		{
			ToolItem barbedWireTool = Gameplay.BarbedWireTool;
			if ((bool)barbedWireTool && barbedWireTool.IsEquipped)
			{
				damageAmount = Mathf.FloorToInt((float)damageAmount * Gameplay.BarbedWireDamageTakenMultiplier);
			}
		}
		playerData.TakeHealth(damageAmount, IsInLifebloodState, allowFracturedMaskBreak);
		if (justTakeHealth)
		{
			EventRegister.SendEvent(EventRegisterEvents.HealthUpdate);
		}
		else
		{
			HeroDamaged();
		}
		ResetHunterUpgCrestState();
		DeliveryQuestItem.TakeHit(damageAmount);
	}
	if (playEffects)
	{
		damageEffectFSM.SendEvent(damageEvent);
		audioCtrl.PlaySound(HeroSounds.TAKE_HIT, playVibration: true);
		if (isFrostDamage)
		{
			woundFrostAudioTable.SpawnAndPlayOneShot(transform.position);
		}
	}
	EventRegister.SendEvent(EventRegisterEvents.HeroDamagedExtra);
	if (num && canDie)
	{
		if (playerData.health == 0)
		{
			deathAudioTable.SpawnAndPlayOneShot(transform.position);
			StartCoroutine(Die(nonLethal: false, isFrostDamage));
			return;
		}
		DoBindReminder();
	}
	EventRegister.SendEvent(EventRegisterEvents.HealthUpdate);
}


// 配套绑定（MCP resolve）:
//   ToolItem.IsEquipped           -> Boolean 属性 (17000616:P)
//   ToolItem.SavedData            -> ToolItemsData.Data 属性 (1700061B:P)
//   ToolItemsData.Data.AmountLeft -> Int32 字段 (04009532:F)
