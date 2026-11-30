using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

[AttributeUsage(AttributeTargets.Field, Inherited = false)]
public sealed class KeybindDefinitionAttribute : Attribute
{
    public string Id { get; }
    public string DisplayName { get; }
    public string Category { get; }
    public int Order { get; }
    public bool ShowInControlsMenu { get; }
    public bool Editable { get; }

    public KeybindDefinitionAttribute(
        string id,
        string displayName,
        string category,
        int order,
        bool showInControlsMenu = true,
        bool editable = true
    )
    {
        Id = id;
        DisplayName = displayName;
        Category = category;
        Order = order;
        ShowInControlsMenu = showInControlsMenu;
        Editable = editable;
    }
}

public static class KeybindDefinitions
{
    private static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private static readonly Dictionary<string, FieldInfo> FieldsById = new();
    private static readonly Dictionary<string, KeybindDefinitionAttribute> DefinitionsById = new();
    private static readonly Dictionary<string, int> CategoryOrder = new(StringComparer.Ordinal);


    static KeybindDefinitions()
    {
        foreach (FieldInfo field in typeof(PlayerInput).GetFields(Flags).OrderBy(field => field.MetadataToken))
        {
            var definition = field.GetCustomAttribute<KeybindDefinitionAttribute>();
            if (definition == null)
                continue;
            if (!CategoryOrder.ContainsKey(definition.Category))
                CategoryOrder.Add(definition.Category, CategoryOrder.Count);
            string normalizedId = Normalize(definition.Id);
            if (!FieldsById.TryAdd(normalizedId, field))
                throw new InvalidOperationException($"Duplicate keybind ID '{definition.Id}' on {field.Name}.");
            DefinitionsById.Add(normalizedId, definition);
        }
    }


    public static bool TryGetField(string id, out FieldInfo field)
        => FieldsById.TryGetValue(Normalize(id), out field);
    
    public static bool TryGetDefinition(string id, out KeybindDefinitionAttribute definition)
        => DefinitionsById.TryGetValue(Normalize(id), out definition);
    
    public static IReadOnlyList<KeybindDefinitionAttribute> GetAll()
    {
        var result = new List<KeybindDefinitionAttribute>(DefinitionsById.Values);
        result.Sort((a, b) =>
        {
            int category = CategoryOrder[a.Category].CompareTo(CategoryOrder[b.Category]);
            return category != 0
                ? category : a.Order.CompareTo(b.Order);
        });
        return result;
    }

    public static string Normalize(string id)
        => string.IsNullOrWhiteSpace(id)
            ? string.Empty : id.Replace(" ", "").Replace("-", "").ToLowerInvariant();
}
