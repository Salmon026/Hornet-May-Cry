using System;
using BepInEx.Logging;
using CrestsEvolve.Core.Events;
using CrestsEvolve.GameInterop.Reflection;
using UnityEngine;

namespace CrestsEvolve.GameInterop.Input;

/// <summary>
/// 技能键信号探针：读取游戏原生 inputActions，按候选 action 名（默认 cast）
/// 在 WasPressed 时发布 SkillUsed。找不到候选时自动禁用并输出可用成员（不回落固定键）。
/// </summary>
public sealed class SkillUseSignalSource : MonoBehaviour
{
    private ManualLogSource? _log;
    private GameEventHub? _events;
    private string[] _candidates = { "cast" };
    private object? _actionSet;
    private NativeInputAdapter.ActionReader? _skill;
    private bool _disabled;
    private bool _warned;

    public void Initialize(ManualLogSource log, GameEventHub events, string candidates)
    {
        _log = log;
        _events = events;
        _candidates = (candidates ?? "cast")
            .Split(new[] { ',', ';', '|' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(candidate => candidate.Trim())
            .Where(candidate => candidate.Length > 0)
            .ToArray();
    }

    private void Update()
    {
        if (_disabled || _events == null) return;
        var hero = HeroController.instance;
        if (hero == null) return;

        if (_actionSet == null) Bind(hero);
        if (_skill == null) return;
        if (_skill.WasPressed())
            _events.Publish(new SkillUseEvent("input.skill", _skill.Name));
    }

    private void Bind(HeroController hero)
    {
        object? inputHandler = ReflectionLookup.ReadMember(hero, "inputHandler", "InputHandler");
        if (inputHandler == null)
        {
            var inputHandlerType = HarmonyLib.AccessTools.TypeByName("InputHandler");
            inputHandler = ReflectionLookup.ReadStaticMember(inputHandlerType, "Instance", "instance");
        }

        _actionSet = inputHandler == null
            ? null
            : ReflectionLookup.ReadMember(inputHandler, "inputActions", "InputActions", "actions", "Actions");

        if (_actionSet == null)
        {
            WarnOnce("Unable to resolve inputActions for the skill signal. Fire-blade driver stays disabled.");
            _disabled = true;
            return;
        }

        _skill = NativeInputAdapter.FindAction(_actionSet, _candidates);
        if (_skill != null)
        {
            _log?.LogInfo($"[SkillSignal][probe] bound action '{_skill.Name}'");
            return;
        }

        WarnOnce(
            $"Skill action candidates not found ({string.Join(", ", _candidates)}). " +
            $"Available members: {ReflectionLookup.GetMemberNames(_actionSet.GetType())}");
        _disabled = true;
    }

    private void WarnOnce(string message)
    {
        if (_warned) return;
        _warned = true;
        _log?.LogWarning($"[SkillSignal][probe] {message}");
    }
}
