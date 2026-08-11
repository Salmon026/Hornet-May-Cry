using System;
using BepInEx.Logging;
using HutongGames.PlayMaker;
using Silksong.FsmUtil;
using UnityEngine;

namespace CrestsEvolve.GameInterop.Patches;

/// <summary>
/// BEA-005：强化状态中再次治疗时，跳过野兽强化动作前摇（Bind FSM 的 Warrior Kickup），
/// 并在 Dazzle? 入口关闭爪镜（Claw Mirror）。
///
/// 证据：heroloading_assets_all.bundle 静态 FSM 导出（Hero_Hornet | Bind）：
/// Take Control --[WARRIOR]--> Warrior Kickup --[FINISHED]--> Warrior；
/// Binding --[FOCUS COMPLETED]--> Dazzle?。本补丁只做运行时 FSM 旁路，不改原 Action。
/// </summary>
public static class BeastRageBindFsmPatch
{
    public static bool Enabled { get; set; }

    private static ManualLogSource? _log;
    private static bool _warned;

    public static void Configure(ManualLogSource log)
    {
        _log = log;
        _warned = false;
    }

    public static void Postfix(PlayMakerFSM __instance)
    {
        if (!Enabled || __instance == null || __instance.Fsm == null) return;
        if (__instance.FsmName != "Bind") return;
        if (__instance.gameObject == null ||
            !__instance.gameObject.name.StartsWith("Hero_Hornet", StringComparison.Ordinal))
        {
            return;
        }
        if (__instance.GetComponent<BindFsmMarker>() != null) return;

        try
        {
            var kickup = __instance.GetState("Warrior Kickup");
            var dazzle = __instance.GetState("Dazzle?");
            if (kickup == null || dazzle == null)
            {
                WarnOnce(new InvalidOperationException(
                    $"Bind FSM states missing: Warrior Kickup={kickup != null}, Dazzle?={dazzle != null}"));
                return;
            }

            kickup.InsertAction(0, new SkipWarriorKickupAction());
            dazzle.InsertAction(0, new SuppressDazzleAction());
            __instance.gameObject.AddComponent<BindFsmMarker>();

            _log?.LogInfo(
                "[BeastRageBind] BEA-005 hooks installed: skip Warrior Kickup + suppress Dazzle? while in Rage mode.");
        }
        catch (Exception ex)
        {
            WarnOnce(ex);
        }
    }

    private static void WarnOnce(Exception ex)
    {
        if (_warned) return;
        _warned = true;
        _log?.LogWarning($"[BeastRageBind] BEA-005 FSM hook disabled: {ex.GetType().Name}: {ex.Message}");
    }

    private sealed class BindFsmMarker : MonoBehaviour
    {
    }

    /// <summary>
    /// 插入 Warrior Kickup 首位的旁路：强化中直接发 FINISHED 跳 Warrior，避免跃起前摇。
    /// 非强化时 Finish 自身且不阻止原 Action。
    /// </summary>
    private sealed class SkipWarriorKickupAction : FsmStateAction
    {
        public override void OnEnter()
        {
            try
            {
                var hero = HeroController.instance;
                if (hero != null && hero.WarriorState.IsInRageMode)
                {
                    Fsm.Event("FINISHED");
                }
            }
            catch
            {
                // 不阻断原版 bind；失败时按原版行为执行。
            }

            Finish();
        }
    }

    /// <summary>
    /// 插入 Dazzle? 首位的旁路：强化中把 Is Dazzle Equipped 置 false，
    /// 让原 BoolTest 直接走 FINISHED，从而不生成爪镜闪光。
    /// 下一次完整 Bind 会由 Set Bind Anims 重新计算工具佩戴，因此不会永久关闭爪镜。
    /// </summary>
    private sealed class SuppressDazzleAction : FsmStateAction
    {
        public override void OnEnter()
        {
            try
            {
                var hero = HeroController.instance;
                if (hero != null && hero.WarriorState.IsInRageMode)
                {
                    var dazzleEquipped = Fsm.Variables.FindFsmBool("Is Dazzle Equipped");
                    if (dazzleEquipped != null)
                    {
                        dazzleEquipped.Value = false;
                    }
                }
            }
            catch
            {
                // 不阻断原版 Dazzle 判定。
            }

            Finish();
        }
    }
}
