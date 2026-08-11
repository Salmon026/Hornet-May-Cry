// 来源程序集: Hollow Knight Silksong_Data\Managed\Assembly-CSharp.dll
// MVID: d16b7df8836a4f5694711c32983a4eee
// 程序集 SHA-256: 70713BB2B1F1B0C4C6B7007FA6A8446CF79818CB5E308C48C094C4D1DE7114BB
// 工具: DecompilerServer 1.3.7.0 (MCP) via tools/decompiler_mcp_client.py
// 日期: 2026-08-11
// 说明: 本文件为 MCP 反编译摘录，用于 Key 查证，不进入发布包。

// ===== PlayerData.CurrentMaxHealth =====

using UnityEngine;

public int CurrentMaxHealth
{
	get
	{
		if (BossSequenceController.BoundShell)
		{
			return Mathf.Min(maxHealth, BossSequenceController.BoundMaxHealth);
		}
		return maxHealth;
	}
}


// ===== PlayerData.AddHealth =====

public void AddHealth(int amount)
{
	if (health + amount >= maxHealth)
	{
		health = maxHealth;
	}
	else
	{
		health += amount;
	}
	if (health >= CurrentMaxHealth)
	{
		health = maxHealth;
	}
}


// ===== PlayerData.AddToMaxHealth =====

public void AddToMaxHealth(int amount)
{
	maxHealthBase += amount;
	maxHealth += amount;
	prevHealth = health;
	health = maxHealth;
}


// ===== PlayerData.MaxHealth =====

public void MaxHealth()
{
	prevHealth = health;
	health = CurrentMaxHealth;
}


// ===== HeroController.MaxHealth =====

public void MaxHealth()
{
	ResetLifebloodState();
	proxyFSM.SendEvent("HeroCtrl-MaxHealth");
	playerData.MaxHealth();
	UpdateBlueHealth();
	EventRegister.SendEvent(EventRegisterEvents.HeroHealedToMax);
	ResetAllCrestState();
	ResetMaggotCharm();
}


// ===== HeroController.MaxHealthKeepBlue =====

public void MaxHealthKeepBlue()
{
	int healthBlue = playerData.healthBlue;
	playerData.MaxHealth();
	UpdateBlueHealth();
	playerData.healthBlue = healthBlue;
	EventRegister.SendEvent(EventRegisterEvents.HeroHealed);
}


// ===== HeroController.AddToMaxHealth =====

public void AddToMaxHealth(int amount)
{
	playerData.AddToMaxHealth(amount);
	gm.QueueAchievement("FIRST_MASK");
	int current = (playerData.maxHealthBase - 5) * 4;
	gm.QueueAchievementProgress("ALL_MASKS", current, 20);
}


