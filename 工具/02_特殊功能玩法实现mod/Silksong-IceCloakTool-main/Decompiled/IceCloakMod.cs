using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using GlobalEnums;
using HarmonyLib;
using TeamCherry.Localization;
using UnityEngine;

[BepInPlugin("com.silksong.icecloak", "Ice Cloak Tool", "1.0")]
public class IceCloakMod : BaseUnityPlugin
{
	private static ToolItem CustomTool;

	private static float CoolDown = 2f;

	private static bool SilkFix = false;

	private static int ReturnSilk;

	private static ManualLogSource logger;

	private static float Charge = 0f;

	private static float ChargeCool = 0f;

	private static readonly float maxCharge = 100f;

	private static Color backgroundColor;

	private static Color barColor;

	private static Color fullBarColor;

	private static string currentText;

	private static Color textColor;

	private static bool isShaking;

	private static bool reviveEnabled = false;

	private static readonly Dictionary<string, List<(string key, string value)>> dict = new Dictionary<string, List<(string, string)>>(StringComparer.OrdinalIgnoreCase);

	private void Awake()
	{
		((BaseUnityPlugin)this).Logger.LogInfo((object)"Loading Plugin...");
		logger = ((BaseUnityPlugin)this).Logger;
		SetupTool("IceDash", "Ice Cloak", "A Gleaming Cloak Of Ice.<br><br>When Fully Charged, Allows The Bearer To Dash Sharply Through Enemies Using Ice!");
		((BaseUnityPlugin)this).Logger.LogInfo((object)"Plugin loaded and initialized!");
		Harmony.CreateAndPatchAll(typeof(IceCloakMod), (string)null);
	}

	[HarmonyPostfix]
	[HarmonyPatch(typeof(GameManager), "SetLoadedGameData", new Type[]
	{
		typeof(SaveGameData),
		typeof(int)
	})]
	private static void SetLoadedGameData_Postfix(GameManager __instance, SaveGameData saveGameData, int saveSlot)
	{
		CustomTool = CreateTool("IceDash", ToolItemType.Blue, GetTool("Revenge Crystal"), null, null, useCountKey: true);
		try
		{
			ChargeCool = 0f;
			Charge = 0f;
			logger.LogInfo((object)"Loaded!");
		}
		catch (Exception arg)
		{
			logger.LogError((object)$"Failed to load, exited with: {arg}");
		}
		if (GetTool("Pinstress Tool").IsUnlockedNotHidden && GetTool("Revenge Crystal").IsUnlocked)
		{
			logger.LogInfo((object)"Unlocking...");
			CustomTool.Unlock();
		}
		else if (!GetTool("Pinstress Tool").IsUnlockedNotHidden || !GetTool("Revenge Crystal").IsUnlocked)
		{
			logger.LogInfo((object)"Locking...");
			CustomTool.Lock();
		}
	}

	private void Update()
	{
		CoolDown += Time.deltaTime;
		if (UnityEngine.Object.FindFirstObjectByType<GameManager>() != null && GameManager.instance.GameState == GameState.PLAYING && UnityEngine.Object.FindFirstObjectByType<UIManager>() != null && UIManager.instance.uiState == UIState.PLAYING)
		{
			ChargeCool += Time.deltaTime;
			if (ChargeCool >= 1.5f)
			{
				Charge -= Time.deltaTime * 2f;
				if (Charge < 0f)
				{
					Charge = 0f;
				}
			}
		}
		if (Charge > 0f && PlayerData.instance.atBench)
		{
			Charge = 0f;
		}
	}

	private void OnGUI()
	{
		if (reviveEnabled)
		{
			Rect position = new Rect(Screen.width / 2 - 200, Screen.height / 2 - 25, 400f, 50f);
			if (isShaking)
			{
				float num = 5f;
				position.y += UnityEngine.Random.Range(0f - num, num);
				position.x += UnityEngine.Random.Range(0f - num, num);
			}
			GUIStyle gUIStyle = new GUIStyle();
			gUIStyle.fontSize = 32;
			gUIStyle.normal.textColor = ((textColor == Color.clear) ? Color.white : textColor);
			gUIStyle.alignment = TextAnchor.MiddleCenter;
			GUIStyle gUIStyle2 = new GUIStyle();
			gUIStyle2.fontSize = 34;
			gUIStyle2.normal.textColor = Color.black;
			gUIStyle2.alignment = TextAnchor.MiddleCenter;
			GUI.Label(position, currentText, gUIStyle2);
			GUI.Label(position, currentText, gUIStyle);
		}
		if (CustomTool != null && CustomTool.IsEquipped && UIManager.instance.uiState == UIState.PLAYING && GameManager.instance != null && GameManager.instance.GameState == GameState.PLAYING)
		{
			Texture2D whiteTexture = Texture2D.whiteTexture;
			float width = (float)Screen.width * 0.01f;
			float num2 = (float)Screen.height * 0.25f;
			float x = (float)Screen.width * 0.01f;
			float y = (float)Screen.height / 2f - num2 / 2f;
			GUI.BeginGroup(new Rect(x, y, width, num2));
			float num3 = Mathf.Clamp01(Charge / maxCharge);
			float num4 = num2 * num3;
			float y2 = num2 - num4;
			if (backgroundColor == Color.clear || barColor == Color.clear || fullBarColor == Color.clear)
			{
				backgroundColor = RGB(100f, 100f, 100f, 70f);
				barColor = RGB(0f, 200f, 200f);
				fullBarColor = RGB(0f, 255f, 255f);
			}
			GUI.color = backgroundColor;
			GUI.DrawTexture(new Rect(0f, 0f, width, num2), whiteTexture);
			if (num3 >= 1f)
			{
				GUI.color = fullBarColor;
			}
			else
			{
				GUI.color = barColor;
			}
			GUI.DrawTexture(new Rect(0f, y2, width, num4), whiteTexture);
			GUI.color = Color.white;
			GUI.EndGroup();
		}
	}

	private static Color RGB(float R, float G, float B, float o = 100f)
	{
		return new Color(R / 255f, G / 255f, B / 255f, o / 100f);
	}

	[HarmonyPostfix]
	[HarmonyPatch(typeof(HeroController), "HeroDash")]
	private static void HeroDash_PostFix(HeroController __instance, bool startAlreadyDashing)
	{
		if (CustomTool != null && CustomTool.IsEquipped && !startAlreadyDashing && Charge >= maxCharge && CoolDown >= 2f && HeroController.instance.vertical_input != 0f)
		{
			typeof(HeroController).GetMethod("StartInvulnerable", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.InvokeMethod).Invoke(__instance, new object[1] { __instance.INVUL_TIME_SILKDASH + 0.2f });
			SilkFix = true;
			(typeof(HeroController).GetField("skillEventTarget", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(__instance) as PlayMakerFSM).SendEvent("SILK CHARGE");
			CoolDown = 0f;
			Charge = 0f;
		}
		else if (CustomTool.IsEquipped && !startAlreadyDashing && Charge < maxCharge)
		{
			Charge += 1f;
			ChargeCool = 0f;
		}
	}

	public static IEnumerator writeText(string text)
	{
		currentText = "";
		for (int i = 0; i < text.Length; i++)
		{
			currentText += text[i];
			for (float timer = 0f; timer < 0.05f; timer += Time.unscaledDeltaTime)
			{
				yield return null;
			}
		}
	}

	public static IEnumerator triggerRevive()
	{
		TimeManager.TimeControlInstance deathTimeControl = TimeManager.CreateTimeControl(0f);
		try
		{
			for (float timer = 0f; timer < 0.5f; timer += Time.unscaledDeltaTime)
			{
				yield return null;
			}
			yield return writeText("...");
			for (float timer2 = 0f; timer2 < 1.5f; timer2 += Time.unscaledDeltaTime)
			{
				yield return null;
			}
			yield return writeText("You Died");
			for (float timer3 = 0f; timer3 < 2f; timer3 += Time.unscaledDeltaTime)
			{
				yield return null;
			}
			yield return writeText(". . .");
			for (float timer4 = 0f; timer4 < 1.5f; timer4 += Time.unscaledDeltaTime)
			{
				yield return null;
			}
			textColor = Color.red;
			isShaking = true;
			yield return writeText("Don't let it happen again.");
			for (float timer5 = 0f; timer5 < 2.5f; timer5 += Time.unscaledDeltaTime)
			{
				yield return null;
			}
		}
		finally
		{
			isShaking = false;
			currentText = "";
			textColor = Color.white;
			HeroController.instance.ResetState();
			GameCameras.instance.hudCamera.enabled = true;
			HeroController.instance.AddHealth(3);
			deathTimeControl.Release();
		}
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(HeroController), "Die")]
	private static bool Die_PreFix(HeroController __instance, bool nonLethal, bool frostDeath, ref IEnumerator __result)
	{
		if (reviveEnabled && Charge >= maxCharge)
		{
			Charge = 0f;
			__result = triggerRevive();
			return false;
		}
		return true;
	}

	[HarmonyPostfix]
	[HarmonyPatch(typeof(HeroController), "TakeDamage")]
	private static void TakeDamage_PostFix(HeroController __instance, GameObject go, CollisionSide damageSide, int damageAmount, HazardType hazardType, DamagePropertyFlags damagePropertyFlags = DamagePropertyFlags.None)
	{
		Charge += damageAmount * 3;
		ChargeCool = 0f;
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(HealthManager), "Hit")]
	private static void Hit_PreFix(HealthManager __instance, HitInstance hitInstance)
	{
		if (hitInstance.IsFirstHit && CustomTool.IsEquipped)
		{
			ChargeCool = 0f;
			Charge += 5f;
		}
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(PlayMakerFSM), "SendEvent")]
	private static void SendEvent_PreFix(PlayMakerFSM __instance, string eventName)
	{
		if (eventName == "SILK CHARGE" && SilkFix)
		{
			int num = PlayerData.instance.silk - PlayerData.instance.SilkSkillCost;
			if (num < 0)
			{
				ReturnSilk = PlayerData.instance.silk;
			}
			else
			{
				ReturnSilk = PlayerData.instance.SilkSkillCost;
			}
		}
	}

	[HarmonyPostfix]
	[HarmonyPatch(typeof(EventRegister), "SendEvent", new Type[]
	{
		typeof(int),
		typeof(GameObject)
	})]
	private static void ESendEvent_PostFix(EventRegister __instance, int eventNameHash, GameObject excludeGameObject = null)
	{
		if (eventNameHash == EventRegisterEvents.HeroHealed && CustomTool.IsEquipped)
		{
			ChargeCool = 0f;
			Charge += 10f;
		}
	}

	[HarmonyPostfix]
	[HarmonyPatch(typeof(PlayMakerFSM), "SendEvent")]
	private static void SendEvent_PostFix(PlayMakerFSM __instance, string eventName)
	{
		if (eventName == "SILK CHARGE" && SilkFix)
		{
			HeroController.instance.AddSilk(ReturnSilk, heroEffect: false);
			SilkFix = false;
		}
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(Language), "Has", new Type[]
	{
		typeof(string),
		typeof(string)
	})]
	private static bool Has_Prefix(string key, string sheetTitle, ref bool __result)
	{
		if (dict.ContainsKey(sheetTitle) && dict[sheetTitle].Find(((string key, string value) item) => item.key == key).key == key)
		{
			__result = true;
			return false;
		}
		return true;
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(Language), "Get", new Type[]
	{
		typeof(string),
		typeof(string)
	})]
	private static bool Get_Prefix(string key, string sheetTitle, ref string __result)
	{
		if (dict.ContainsKey(sheetTitle))
		{
			(string, string) tuple = dict[sheetTitle].Find(((string key, string value) item) => item.key == key);
			if (tuple.Item1 == key)
			{
				__result = tuple.Item2;
				return false;
			}
		}
		return true;
	}

	private static void AddSheetEntry(string sheet, string key, string value)
	{
		if (!dict.ContainsKey(sheet))
		{
			dict.Add(sheet, new List<(string, string)>());
		}
		List<(string, string)> list = dict[sheet];
		list.RemoveAll(((string key, string value) touple) => touple.key == key);
		list.Add((key, value));
	}

	private static ToolItem GetTool(string tool)
	{
		return ToolItemManager.GetToolByName(tool);
	}

	public static void SetFieldVal<t>(string field, BindingFlags flags, object obj, object val)
	{
		Type typeFromHandle = typeof(t);
		FieldInfo field2 = typeFromHandle.GetField(field, flags);
		if (field2 != null)
		{
			field2.SetValue(obj, val);
		}
		else
		{
			typeFromHandle.GetProperty(field, flags)?.SetValue(obj, val);
		}
	}

	public static object GetFieldVal<t>(string field, BindingFlags flags, object obj)
	{
		Type typeFromHandle = typeof(t);
		FieldInfo field2 = typeFromHandle.GetField(field, flags);
		if (field2 != null)
		{
			return field2.GetValue(obj);
		}
		return typeFromHandle.GetProperty(field, flags)?.GetValue(obj);
	}

	public static void SetupTool(string name, string displayName, string description)
	{
		AddSheetEntry("Tools", name.ToUpper() + "_NAME", displayName);
		AddSheetEntry("Tools", name.ToUpper() + "_DESC", description);
	}

	public static ToolItemBasic CreateTool(string name, ToolItemType type, ToolItem origin, Sprite? sprite = null, ToolItemsData.Data? data = null, bool useCountKey = false)
	{
		ToolItemBasic toolItemBasic = new ToolItemBasic();
		BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic;
		ToolItemsData.Data savedData = data ?? new ToolItemsData.Data
		{
			IsUnlocked = true,
			IsHidden = false,
			HasBeenSeen = true,
			HasBeenSelected = true,
			AmountLeft = 0
		};
		toolItemBasic.name = name;
		SetFieldVal<ToolItemBasic>("displayName", flags, toolItemBasic, new LocalisedString("Tools", name.ToUpper() + "_NAME"));
		SetFieldVal<ToolItemBasic>("description", flags, toolItemBasic, new LocalisedString("Tools", name.ToUpper() + "_DESC"));
		SetFieldVal<ToolItemBasic>("inventorySprite", flags, toolItemBasic, sprite ?? origin.GetInventorySprite(ToolItem.IconVariants.Default));
		SetFieldVal<ToolItem>("type", flags, toolItemBasic, type);
		SetFieldVal<ToolItem>("BaseStorageAmount", flags, toolItemBasic, 0);
		if (useCountKey)
		{
			SetFieldVal<ToolItem>("countKey", flags, toolItemBasic, origin.CountKey);
		}
		toolItemBasic.SavedData = savedData;
		((ToolItemList)GetFieldVal<ToolItemManager>("toolItems", flags, ManagerSingleton<ToolItemManager>.Instance)).Add(toolItemBasic);
		return toolItemBasic;
	}

	[HarmonyPostfix]
	[HarmonyPatch(typeof(ToolItem), "Unlock")]
	public static void Unlock_Postfix(ToolItem __instance, Action afterTutorialMsg = null, ToolItem.PopupFlags popupFlags = ToolItem.PopupFlags.Default)
	{
		if (__instance != null)
		{
			if (__instance.name == GetTool("Pinstress Tool").name && GetTool("Revenge Crystal").IsUnlocked)
			{
				CustomTool.Unlock();
			}
			if (__instance.name == CustomTool.name)
			{
				ToolItemsData.Data savedData = GetTool("Revenge Crystal").SavedData;
				savedData.IsHidden = true;
				GetTool("Revenge Crystal").SavedData = savedData;
			}
			if (__instance.name == GetTool("Revenge Crystal").name && GetTool("Pinstress Tool").IsUnlockedNotHidden)
			{
				CustomTool.Unlock();
			}
		}
	}

	[HarmonyPostfix]
	[HarmonyPatch(typeof(ToolItem), "Lock")]
	public static void Lock_Postfix(ToolItem __instance)
	{
		if (__instance != null)
		{
			if (__instance.name == GetTool("Pinstress Tool").name)
			{
				CustomTool.Lock();
			}
			if (__instance.name == CustomTool.name)
			{
				ToolItemsData.Data savedData = GetTool("Revenge Crystal").SavedData;
				savedData.IsHidden = false;
				GetTool("Revenge Crystal").SavedData = savedData;
			}
		}
	}
}
