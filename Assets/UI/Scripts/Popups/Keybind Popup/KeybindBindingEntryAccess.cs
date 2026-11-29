using System;
using System.Reflection;

public static class KeybindBindingEntryAccess
{
    public const BindingFlags InstanceFields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;


    public static bool HasMember(object target, string name)
    {
        if (target == null)
            return false;
        return
            target.GetType().GetField(name, InstanceFields) != null ||
            target.GetType().GetProperty(name, InstanceFields) != null;
    }

    public static object GetMember(object target, string name)
    {
        if (target == null)
            return null;

        FieldInfo field = target.GetType().GetField(name, InstanceFields);
        if (field != null)
            return field.GetValue(target);

        PropertyInfo property = target.GetType().GetProperty(name, InstanceFields);
        return property != null && property.CanRead
            ? property.GetValue(target) : null;
    }

    public static bool SetMember(object target, string name, object value)
    {
        if (target == null)
            return false;

        FieldInfo field = target.GetType().GetField(name, InstanceFields);
        if (field != null)
        {
            field.SetValue(target, value);
            return true;
        }

        PropertyInfo property = target.GetType().GetProperty(name, InstanceFields);
        if (property == null || !property.CanWrite)
            return false;

        property.SetValue(target, value);
        return true;
    }

    public static bool SetEnumMember(object target, string name, string enumValue)
    {
        FieldInfo field = target?.GetType().GetField(name, InstanceFields);
        if (field == null || !field.FieldType.IsEnum)
            return false;

        object value = Enum.Parse(field.FieldType, enumValue, true);
        field.SetValue(target, value);
        return true;
    }

    public static string[] GetParts(object entry)
    {
        return entry.GetType().GetField("forward", InstanceFields) != null
            ? new[] { "up", "down", "left", "right", "forward", "backward" }
            : new[] { "up", "down", "left", "right" };
    }

    public static void ClearCompositeMembers(object entry)
    {
        foreach (string part in GetParts(entry))
            SetMember(entry, part, string.Empty);
    }
}
