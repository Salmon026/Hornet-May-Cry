using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace CrestsEvolve.GameInterop.Reflection;

/// <summary>
/// 反射查找工具（从原 CrestQuickSwitchIntegration 拆出）。
/// 只允许 GameInterop 层使用；缓存由调用方持有，不得每帧解析。
/// </summary>
public static class ReflectionLookup
{
    private const BindingFlags Flags =
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    public static object? ReadMember(object target, params string[] names)
    {
        Type type = target.GetType();
        foreach (string name in names)
        {
            FieldInfo? field = FindField(type, name);
            if (field != null)
            {
                try { return field.GetValue(target); } catch { }
            }

            PropertyInfo? property = FindProperty(type, name);
            if (property != null && property.CanRead)
            {
                try { return property.GetValue(target, null); } catch { }
            }
        }
        return null;
    }

    public static object? ReadStaticMember(Type? type, params string[] names)
    {
        if (type == null) return null;
        foreach (string name in names)
        {
            FieldInfo? field = FindField(type, name);
            if (field != null && field.IsStatic)
            {
                try { return field.GetValue(null); } catch { }
            }

            PropertyInfo? property = FindProperty(type, name);
            MethodInfo? getter = property?.GetGetMethod(true);
            if (property != null && getter?.IsStatic == true)
            {
                try { return property.GetValue(null, null); } catch { }
            }
        }
        return null;
    }

    public static FieldInfo? FindField(Type type, params string[] names)
    {
        foreach (string name in names)
        {
            FieldInfo? exact = type.GetField(name, Flags);
            if (exact != null) return exact;

            FieldInfo? insensitive = type.GetFields(Flags)
                .FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
            if (insensitive != null) return insensitive;
        }
        return null;
    }

    public static PropertyInfo? FindProperty(Type type, params string[] names)
    {
        foreach (string name in names)
        {
            PropertyInfo? exact = type.GetProperty(name, Flags);
            if (exact != null) return exact;

            PropertyInfo? insensitive = type.GetProperties(Flags)
                .FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
            if (insensitive != null) return insensitive;
        }
        return null;
    }

    public static MethodInfo? FindMethod(Type type, string name, params Type[] parameters)
    {
        return parameters.Length == 0
            ? type.GetMethods(Flags).FirstOrDefault(x =>
                string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase) &&
                x.GetParameters().Length == 0)
            : type.GetMethods(Flags).FirstOrDefault(x =>
                string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase) &&
                x.GetParameters().Select(p => p.ParameterType).SequenceEqual(parameters));
    }

    public static PropertyInfo? FindBoolProperty(Type type, params string[] names) =>
        names.Select(name => FindProperty(type, name))
            .FirstOrDefault(property => property?.PropertyType == typeof(bool));

    public static MethodInfo? FindBoolMethod(Type type, params string[] names) =>
        names.Select(name => FindMethod(type, name))
            .FirstOrDefault(method => method?.ReturnType == typeof(bool));

    public static PropertyInfo? FindVectorProperty(Type type, params string[] names) =>
        names.Select(name => FindProperty(type, name))
            .FirstOrDefault(property => property?.PropertyType == typeof(Vector2));

    public static FieldInfo? FindVectorField(Type type, params string[] names) =>
        names.Select(name => FindField(type, name))
            .FirstOrDefault(field => field?.FieldType == typeof(Vector2));

    public static MethodInfo? FindVectorMethod(Type type, params string[] names) =>
        names.Select(name => FindMethod(type, name))
            .FirstOrDefault(method => method?.ReturnType == typeof(Vector2));

    public static IEnumerable<string> GetMemberNames(Type type)
    {
        const BindingFlags instanceFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        return type.GetFields(instanceFlags).Select(x => x.Name)
            .Concat(type.GetProperties(instanceFlags).Select(x => x.Name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase);
    }
}
