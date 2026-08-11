using System.Collections.Generic;
using BepInEx.Logging;
using CrestsEvolve.GameInterop.Reflection;
using UnityEngine;

namespace CrestsEvolve.GameInterop.Input;

public static class DirectionMasks
{
    public const int Up = 1;
    public const int Down = 2;
    public const int Left = 4;
    public const int Right = 8;
}

public readonly struct InputFrame
{
    public InputFrame(
        bool mainHeld,
        bool mainPressed,
        bool mainReleased,
        int directionMask)
    {
        MainHeld = mainHeld;
        MainPressed = mainPressed;
        MainReleased = mainReleased;
        DirectionMask = directionMask;
    }

    public bool MainHeld { get; }
    public bool MainPressed { get; }
    public bool MainReleased { get; }
    public int DirectionMask { get; }
}

/// <summary>
/// 只读取游戏自己的 inputActions。玩家在设置菜单中改键后，Action 对象本身仍是同一个
/// 逻辑动作，因此键盘、手柄和辅助控制方案会自动跟随游戏设置。
/// </summary>
public sealed class NativeInputAdapter
{
    private static readonly string[] UpCandidates = { "up", "moveUp", "verticalUp", "menuUp" };
    private static readonly string[] DownCandidates = { "down", "moveDown", "verticalDown", "menuDown" };
    private static readonly string[] LeftCandidates = { "left", "moveLeft", "horizontalLeft", "menuLeft" };
    private static readonly string[] RightCandidates = { "right", "moveRight", "horizontalRight", "menuRight" };
    private static readonly string[] MoveVectorCandidates = { "moveVector", "movement", "move", "directionVector" };

    private readonly ManualLogSource _log;
    private object? _actionSet;
    private ActionReader? _main;
    private ActionReader? _up;
    private ActionReader? _down;
    private ActionReader? _left;
    private ActionReader? _right;
    private VectorReader? _moveVector;
    private bool _warnedNotReady;

    public NativeInputAdapter(ManualLogSource log) => _log = log;

    public bool IsReady =>
        _actionSet != null &&
        _main != null &&
        ((_up != null && _down != null && _left != null && _right != null) || _moveVector != null);

    public void Reset()
    {
        _actionSet = null;
        _main = _up = _down = _left = _right = null;
        _moveVector = null;
        _warnedNotReady = false;
    }

    public void Bind(HeroController hero, IReadOnlyList<string> mainCandidates)
    {
        Reset();
        _actionSet = ResolveActionSet(hero);
        if (_actionSet == null)
        {
            WarnOnce("Unable to resolve the game's inputActions object. Quick switching is disabled; no fixed-key fallback will be used.");
            return;
        }

        _main = FindAction(_actionSet, mainCandidates);
        _up = FindAction(_actionSet, UpCandidates);
        _down = FindAction(_actionSet, DownCandidates);
        _left = FindAction(_actionSet, LeftCandidates);
        _right = FindAction(_actionSet, RightCandidates);
        _moveVector = FindVector(_actionSet, MoveVectorCandidates);

        if (!IsReady)
        {
            string members = string.Join(", ", ReflectionLookup.GetMemberNames(_actionSet.GetType()));
            WarnOnce(
                "Native input actions were found, but one or more required actions could not be mapped. " +
                $"Available members: {members}");
            return;
        }

        _log.LogInfo(
            "[CrestQuickSwitch] Native input bound: " +
            $"main={_main?.Name}; up={_up?.Name}; down={_down?.Name}; " +
            $"left={_left?.Name}; right={_right?.Name}; vector={_moveVector?.Name}");
    }

    public void RefreshIfActionSetChanged(HeroController hero, IReadOnlyList<string> mainCandidates)
    {
        object? current = ResolveActionSet(hero);
        if (current == null)
        {
            if (_actionSet != null) Reset();
            return;
        }

        if (!ReferenceEquals(current, _actionSet)) Bind(hero, mainCandidates);
    }

    public InputFrame ReadFrame()
    {
        if (!IsReady || _main == null) return default;

        int mask = 0;
        if (_up?.IsPressed() == true) mask |= DirectionMasks.Up;
        if (_down?.IsPressed() == true) mask |= DirectionMasks.Down;
        if (_left?.IsPressed() == true) mask |= DirectionMasks.Left;
        if (_right?.IsPressed() == true) mask |= DirectionMasks.Right;

        if (mask == 0 && _moveVector != null)
        {
            Vector2 vector = _moveVector.Read();
            const float threshold = 0.45f;
            if (vector.y > threshold) mask |= DirectionMasks.Up;
            if (vector.y < -threshold) mask |= DirectionMasks.Down;
            if (vector.x < -threshold) mask |= DirectionMasks.Left;
            if (vector.x > threshold) mask |= DirectionMasks.Right;
        }

        return new InputFrame(
            _main.IsPressed(),
            _main.WasPressed(),
            _main.WasReleased(),
            mask);
    }

    private object? ResolveActionSet(HeroController hero)
    {
        object? inputHandler = ReflectionLookup.ReadMember(hero, "inputHandler", "InputHandler");

        if (inputHandler == null)
        {
            System.Type? inputHandlerType = HarmonyLib.AccessTools.TypeByName("InputHandler");
            inputHandler = ReflectionLookup.ReadStaticMember(inputHandlerType, "Instance", "instance");
        }

        return inputHandler == null
            ? null
            : ReflectionLookup.ReadMember(inputHandler, "inputActions", "InputActions", "actions", "Actions");
    }

    internal static ActionReader? FindAction(object actionSet, IEnumerable<string> candidates)
    {
        foreach (string candidate in candidates)
        {
            object? action = ReflectionLookup.ReadMember(actionSet, candidate);
            if (action != null)
            {
                var reader = new ActionReader(candidate, action);
                if (reader.CanRead) return reader;
            }
        }
        return null;
    }

    private static VectorReader? FindVector(object actionSet, IEnumerable<string> candidates)
    {
        foreach (string candidate in candidates)
        {
            object? vectorAction = ReflectionLookup.ReadMember(actionSet, candidate);
            if (vectorAction != null)
            {
                var reader = new VectorReader(candidate, vectorAction);
                if (reader.CanRead) return reader;
            }
        }
        return null;
    }

    private void WarnOnce(string message)
    {
        if (_warnedNotReady) return;
        _warnedNotReady = true;
        _log.LogWarning($"[CrestQuickSwitch] {message}");
    }

    internal sealed class ActionReader
    {
        private readonly object _action;
        private readonly System.Reflection.PropertyInfo? _isPressedProperty;
        private readonly System.Reflection.PropertyInfo? _wasPressedProperty;
        private readonly System.Reflection.PropertyInfo? _wasReleasedProperty;
        private readonly System.Reflection.MethodInfo? _isPressedMethod;
        private readonly System.Reflection.MethodInfo? _wasPressedMethod;
        private readonly System.Reflection.MethodInfo? _wasReleasedMethod;

        public ActionReader(string name, object action)
        {
            Name = name;
            _action = action;
            System.Type type = action.GetType();
            _isPressedProperty = ReflectionLookup.FindBoolProperty(type, "IsPressed", "isPressed");
            _wasPressedProperty = ReflectionLookup.FindBoolProperty(type, "WasPressed", "wasPressed");
            _wasReleasedProperty = ReflectionLookup.FindBoolProperty(type, "WasReleased", "wasReleased");
            _isPressedMethod = ReflectionLookup.FindBoolMethod(type, "IsPressed", "get_IsPressed");
            _wasPressedMethod = ReflectionLookup.FindBoolMethod(type, "WasPressed", "get_WasPressed");
            _wasReleasedMethod = ReflectionLookup.FindBoolMethod(type, "WasReleased", "get_WasReleased");
        }

        public string Name { get; }
        public bool CanRead => _isPressedProperty != null || _isPressedMethod != null;
        public bool IsPressed() => Read(_isPressedProperty, _isPressedMethod);
        public bool WasPressed() => Read(_wasPressedProperty, _wasPressedMethod);
        public bool WasReleased() => Read(_wasReleasedProperty, _wasReleasedMethod);

        private bool Read(System.Reflection.PropertyInfo? property, System.Reflection.MethodInfo? method)
        {
            try
            {
                if (property != null) return (bool)property.GetValue(_action, null);
                if (method != null) return (bool)method.Invoke(_action, null);
            }
            catch { }
            return false;
        }
    }

    private sealed class VectorReader
    {
        private readonly object _action;
        private readonly System.Reflection.PropertyInfo? _property;
        private readonly System.Reflection.FieldInfo? _field;
        private readonly System.Reflection.MethodInfo? _method;

        public VectorReader(string name, object action)
        {
            Name = name;
            _action = action;
            System.Type type = action.GetType();

            _property = ReflectionLookup.FindVectorProperty(type, "Vector", "Value", "RawValue", "Direction");
            _field = ReflectionLookup.FindVectorField(type, "Vector", "Value", "RawValue", "Direction");
            _method = ReflectionLookup.FindVectorMethod(type, "ReadValue", "GetValue", "GetVector");
        }

        public string Name { get; }
        public bool CanRead => _property != null || _field != null || _method != null;

        public Vector2 Read()
        {
            try
            {
                object? value = _property?.GetValue(_action, null)
                                ?? _field?.GetValue(_action)
                                ?? _method?.Invoke(_action, null);
                if (value is Vector2 vector) return vector;
            }
            catch { }
            return Vector2.zero;
        }
    }
}
