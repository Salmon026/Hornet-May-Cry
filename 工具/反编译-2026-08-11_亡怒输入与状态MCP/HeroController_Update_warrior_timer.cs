// 来源程序集: Hollow Knight Silksong_Data\Managed\Assembly-CSharp.dll
// MVID: d16b7df8836a4f5694711c32983a4eee
// 程序集 SHA-256: 70713BB2B1F1B0C4C6B7007FA6A8446CF79818CB5E308C48C094C4D1DE7114BB
// 工具: DecompilerServer 1.3.7.0 (MCP) via tools/decompiler_mcp_client.py
// 日期: 2026-08-11
// 说明: 本文件为 MCP 反编译摘录，用于 Key 查证，不进入发布包。

// HeroController.Update 中狂暴计时块（节选）:

			if (warriorState.IsInRageMode)
			{
				warriorState.RageEffectTimeLeft -= Time.deltaTime;
				if (warriorState.RageEffectTimeLeft <= 0f)
				{
					ResetWarriorRageEffect();
				}
				warriorState.RageHealTimeLeft -= Time.deltaTime;
				if (warriorState.RageHealTimeLeft <= 0f)
				{
					ResetWarriorCrestState();
				}
			}
