using System;
using System.Collections.Generic;
using System.Reflection;

namespace NuageReport.Plugin.Infrastructure;

internal static class GameAccess
{
    private static readonly Dictionary<string, FieldInfo?> FieldCache = new Dictionary<string, FieldInfo?>(StringComparer.Ordinal);

    public static T? Field<T>(object? instance, string fieldName)
        where T : class
    {
        return RawField(instance, fieldName) as T;
    }

    public static int IntField(object? instance, string fieldName, int fallback = 0)
    {
        object? value = RawField(instance, fieldName);
        return value is int intValue ? intValue : fallback;
    }

    public static float FloatField(object? instance, string fieldName, float fallback = 0f)
    {
        object? value = RawField(instance, fieldName);
        return value is float floatValue ? floatValue : fallback;
    }

    public static bool BoolField(object? instance, string fieldName, bool fallback = false)
    {
        object? value = RawField(instance, fieldName);
        return value is bool boolValue ? boolValue : fallback;
    }

    public static void SetFloatFieldAtLeast(object? instance, string fieldName, float minimumValue)
    {
        if (instance == null || string.IsNullOrWhiteSpace(fieldName))
        {
            return;
        }

        try
        {
            FieldInfo? field = FindField(instance.GetType(), fieldName);
            if (field == null || field.FieldType != typeof(float))
            {
                return;
            }

            object? value = field.GetValue(instance);
            float currentValue = value is float floatValue ? floatValue : 0f;
            if (currentValue < minimumValue)
            {
                field.SetValue(instance, minimumValue);
            }
        }
        catch (Exception ex)
        {
            PatchSafety.LogHookHit("GameAccess.FieldWriteFailed", $"{instance.GetType().Name}.{fieldName}: {ex.GetType().Name}", 20);
        }
    }

    public static string? StringField(object? instance, string fieldName)
    {
        return RawField(instance, fieldName) as string;
    }

    public static string EnumText(object? instance, string fieldName)
    {
        object? value = RawField(instance, fieldName);
        return value == null ? string.Empty : value.ToString();
    }

    private static object? RawField(object? instance, string fieldName)
    {
        if (instance == null || string.IsNullOrWhiteSpace(fieldName))
        {
            return null;
        }

        try
        {
            FieldInfo? field = FindField(instance.GetType(), fieldName);
            return field == null ? null : field.GetValue(instance);
        }
        catch (Exception ex)
        {
            PatchSafety.LogHookHit("GameAccess.FieldReadFailed", $"{instance.GetType().Name}.{fieldName}: {ex.GetType().Name}", 20);
            return null;
        }
    }

    private static FieldInfo? FindField(Type type, string fieldName)
    {
        string key = type.FullName + ":" + fieldName;
        if (FieldCache.TryGetValue(key, out FieldInfo? cached))
        {
            return cached;
        }

        Type? current = type;
        while (current != null)
        {
            FieldInfo? field = current.GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field != null)
            {
                FieldCache[key] = field;
                return field;
            }

            current = current.BaseType;
        }

        FieldCache[key] = null;
        return null;
    }
}
