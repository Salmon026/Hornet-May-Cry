using System;
using System.Linq;
using BepInEx.Logging;
using CrestsEvolve.GameInterop.CrestSwitching;
using CrestsEvolve.GameInterop.Reflection;
using UnityEngine;

namespace CrestsEvolve.GameInterop.Input;

/// <summary>
/// 亡怒手动超级亡怒输入桥（上 + 治疗）：只读取游戏 inputActions，
/// 候选动作名来自配置（默认 up / bind 等，U 待探针）；找不到时禁用手动入口，不回退固定键位。
/// </summary>
public sealed class RageInputSource : MonoBehaviour
{
    private ManualLogSource? _log;
    private HeroReflectionCache? _control;
    private string[] _upCandidates = Array.Empty<string>();
    private string[] _healCandidates = Array.Empty<string>();
    private object? _actionSet;
    private NativeInputAdapter.ActionReader? _up;
    private NativeInputAdapter.ActionReader? _heal;
    private Action? _onManualRequest;
    private bool _disabled;
    private bool _warned;

    public void Initialize(
        ManualLogSource log,
        string upCandidates,
        string healCandidates,
        Action onManualRequest)
    {
        _log = log;
        _upCandidates = Parse(upCandidates);
        _healCandidates = Parse(healCandidates);
        _onManualRequest = onManualRequest ?? throw new ArgumentNullException(nameof(onManualRequest));
        _control = new HeroReflectionCache(log);
    }

    private void Update()
    {
        if (_disabled || _onManualRequest == null) return;

        var hero = HeroController.instance;
        if (hero == null) return;

        if (_actionSet == null) Bind(hero);
        if (_up == null || _heal == null) return;
        if (_control != null && !_control.HasControl(hero)) return;

        if (_up.IsPressed() && _heal.WasPressed())
        {
            _onManualRequest();
        }
    }

    private void Bind(HeroController hero)
    {
        _control?.Initialize(hero);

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
            WarnOnce("Unable to resolve inputActions for rage input. Manual super rage stays disabled.");
            _disabled = true;
            return;
        }

        _up = NativeInputAdapter.FindAction(_actionSet, _upCandidates);
        _heal = NativeInputAdapter.FindAction(_actionSet, _healCandidates);
        if (_up != null && _heal != null)
        {
            _log?.LogInfo($"[RageInput][probe] bound up='{_up.Name}' heal='{_heal.Name}'");
            return;
        }

        WarnOnce(
            $"Rage manual input candidates not found (up=[{string.Join(",", _upCandidates)}], heal=[{string.Join(",", _healCandidates)}]). " +
            $"Available members: {ReflectionLookup.GetMemberNames(_actionSet.GetType())}");
        _disabled = true;
    }

    private void WarnOnce(string message)
    {
        if (_warned) return;
        _warned = true;
        _log?.LogWarning($"[RageInput][probe] {message}");
    }

    private static string[] Parse(string value) =>
        (value ?? string.Empty)
        .Split(new[] { ',', ';', '|' }, StringSplitOptions.RemoveEmptyEntries)
        .Select(x => x.Trim())
        .Where(x => x.Length > 0)
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToArray();
}
