// 来源程序集: Hollow Knight Silksong_Data\Managed\Assembly-CSharp.dll
// MVID: d16b7df8836a4f5694711c32983a4eee
// 程序集 SHA-256: 70713BB2B1F1B0C4C6B7007FA6A8446CF79818CB5E308C48C094C4D1DE7114BB
// 工具: DecompilerServer 1.3.7.0 (MCP) via tools/decompiler_mcp_client.py
// 日期: 2026-08-11
// 说明: 本文件为 MCP 反编译摘录，用于 Key 查证，不进入发布包。

// HeroActions 字段（InputHandler.inputActions 的类型）:

//   public PlayerAction Attack Attack;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C63:F
//   public PlayerAction Cast Cast;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C64:F
//   public PlayerAction Dash Dash;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C60:F
//   public PlayerAction Down Down;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C53:F
//   public PlayerAction DreamNail DreamNail;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C62:F
//   public PlayerAction Evade Evade;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C5F:F
//   public PlayerAction Jump Jump;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C5E:F
//   public PlayerAction Left Left;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C50:F
//   public PlayerAction MenuCancel MenuCancel;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C55:F
//   public PlayerAction MenuExtra MenuExtra;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C56:F
//   public PlayerAction MenuSubmit MenuSubmit;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C54:F
//   public PlayerAction MenuSuper MenuSuper;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C57:F
//   public PlayerTwoAxisAction MoveVector MoveVector;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C58:F
//   public PlayerAction OpenInventory OpenInventory;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C6A:F
//   public PlayerAction OpenInventoryJournal OpenInventoryJournal;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C6C:F
//   public PlayerAction OpenInventoryMap OpenInventoryMap;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C6B:F
//   public PlayerAction OpenInventoryQuests OpenInventoryQuests;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C6E:F
//   public PlayerAction OpenInventoryTools OpenInventoryTools;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C6D:F
//   public PlayerAction PaneLeft PaneLeft;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C69:F
//   public PlayerAction PaneRight PaneRight;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C68:F
//   public PlayerAction Pause Pause;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C73:F
//   public PlayerAction QuickCast QuickCast;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C66:F
//   public PlayerAction QuickMap QuickMap;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C65:F
//   public PlayerAction Right Right;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C51:F
//   public PlayerTwoAxisAction RightStick RightStick;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C5D:F
//   public PlayerAction RsDown RsDown;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C5A:F
//   public PlayerAction RsLeft RsLeft;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C5B:F
//   public PlayerAction RsRight RsRight;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C5C:F
//   public PlayerAction RsUp RsUp;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C59:F
//   public PlayerAction SuperDash SuperDash;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C61:F
//   public PlayerAction SwipeInventoryJournal SwipeInventoryJournal;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C70:F
//   public PlayerAction SwipeInventoryMap SwipeInventoryMap;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C6F:F
//   public PlayerAction SwipeInventoryQuests SwipeInventoryQuests;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C72:F
//   public PlayerAction SwipeInventoryTools SwipeInventoryTools;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C71:F
//   public PlayerAction Taunt Taunt;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C67:F
//   public PlayerAction Up Up;  // memberId d16b7df8836a4f5694711c32983a4eee:04000C52:F

// InputHandler.ActionButtonToPlayerAction 映射（反编译）:

using GlobalEnums;
using InControl;
using UnityEngine;

public PlayerAction ActionButtonToPlayerAction(HeroActionButton actionButtonType)
{
	OnStart();
	switch (actionButtonType)
	{
	case HeroActionButton.JUMP:
		return inputActions.Jump;
	case HeroActionButton.ATTACK:
		return inputActions.Attack;
	case HeroActionButton.DASH:
		return inputActions.Dash;
	case HeroActionButton.CAST:
		return inputActions.Cast;
	case HeroActionButton.SUPER_DASH:
		return inputActions.SuperDash;
	case HeroActionButton.QUICK_MAP:
		return inputActions.QuickMap;
	case HeroActionButton.QUICK_CAST:
		return inputActions.QuickCast;
	case HeroActionButton.TAUNT:
		return inputActions.Taunt;
	case HeroActionButton.INVENTORY:
		return inputActions.OpenInventory;
	case HeroActionButton.INVENTORY_MAP:
		return inputActions.OpenInventoryMap;
	case HeroActionButton.INVENTORY_JOURNAL:
		return inputActions.OpenInventoryJournal;
	case HeroActionButton.INVENTORY_TOOLS:
		return inputActions.OpenInventoryTools;
	case HeroActionButton.INVENTORY_QUESTS:
		return inputActions.OpenInventoryQuests;
	case HeroActionButton.DREAM_NAIL:
		return inputActions.DreamNail;
	case HeroActionButton.UP:
		return inputActions.Up;
	case HeroActionButton.DOWN:
		return inputActions.Down;
	case HeroActionButton.LEFT:
		return inputActions.Left;
	case HeroActionButton.RIGHT:
		return inputActions.Right;
	case HeroActionButton.MENU_SUBMIT:
		return inputActions.MenuSubmit;
	case HeroActionButton.MENU_CANCEL:
		return inputActions.MenuCancel;
	case HeroActionButton.MENU_PANE_LEFT:
		return inputActions.PaneLeft;
	case HeroActionButton.MENU_PANE_RIGHT:
		return inputActions.PaneRight;
	case HeroActionButton.MENU_EXTRA:
		return inputActions.MenuExtra;
	case HeroActionButton.MENU_SUPER:
		return inputActions.MenuSuper;
	default:
		Debug.Log("No PlayerAction could be matched to HeroActionButton: " + actionButtonType);
		return null;
	}
}

