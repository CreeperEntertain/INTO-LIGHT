using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using static KeybindControlOptionBuilder;

internal static class KeybindPopupControlFieldBuilder
{
    internal sealed class ControlField
    {
        public string MemberName { get; }
        public DropdownSelector Selector { get; }
        public List<ControlOption> Options { get; }

        public ControlField(string memberName, DropdownSelector selector, List<ControlOption> options)
        {
            MemberName = memberName;
            Selector = selector;
            Options = options;
        }
    }

    internal sealed class ControlFieldDefinition
    {
        public string Label { get; }
        public string MemberName { get; }
        public ControlOptionKind Kind { get; }

        public ControlFieldDefinition(string label, string memberName, ControlOptionKind kind)
        {
            Label = label;
            MemberName = memberName;
            Kind = kind;
        }
    }


    internal static void RefreshControlFields(VisualElement container, List<ControlField> fields, string deviceType, object entry, bool preserveCurrentSelection)
    {
        fields.Clear();
        container.Clear();
        List<ControlFieldDefinition> definitions = GetControlFieldDefinitions(entry, deviceType);
        container.style.display = definitions.Count > 0
            ? DisplayStyle.Flex : DisplayStyle.None;
        if (definitions.Count == 0)
            return;

        container.style.flexDirection = FlexDirection.Row;
        container.style.flexWrap = Wrap.NoWrap;
        foreach (ControlFieldDefinition definition in definitions)
        {
            List<ControlOption> options = GetAvailableControlOptions(deviceType, definition.Kind);
            options.Insert(0, new ControlOption("#", string.Empty));

            VisualElement field = new();
            field.style.flexDirection = FlexDirection.Column;
            field.style.flexGrow = 1;
            field.style.flexShrink = 1;
            field.style.minWidth = 0;
            if (fields.Count > 0)
                field.style.marginLeft = 8;

            Label label = new(definition.Label);
            label.style.color = Color.white;
            label.style.fontSize = 16;
            label.style.marginBottom = 4;
            label.style.alignSelf = Align.FlexStart;

            DropdownSelector dropdown = new();
            dropdown.style.flexGrow = 1;
            dropdown.style.flexShrink = 1;
            dropdown.style.minWidth = 0;

            List<string> labels = new();
            foreach (ControlOption option in options)
                labels.Add(option.Label);

            string selectedLabel = "#";
            if (preserveCurrentSelection)
            {
                string currentPath = GetCurrentControlPath(entry, definition.MemberName);
                selectedLabel = GetControlLabelForPath(currentPath, options) ?? "#";
            }

            dropdown.SetOptions(labels, selectedLabel);

            field.Add(label);
            field.Add(dropdown);
            container.Add(field);
            fields.Add(new ControlField(definition.MemberName, dropdown, options));
        }
    }

    private static List<ControlFieldDefinition> GetControlFieldDefinitions(object entry, string deviceType)
    {
        List<ControlFieldDefinition> definitions = new();
        if (deviceType == "Scroll" || deviceType == "Motion")
            return definitions;
        if (entry is string)
        {
            definitions.Add(new("Selection", null, ControlOptionKind.Button));
            return definitions;
        }
        if (entry is Vector2Input.Source || entry is Vector3Input.Source)
        {
            if (deviceType == "Keyboard")
                foreach (string part in KeybindBindingEntryAccess.GetParts(entry))
                    definitions.Add(new(KeybindControlOptionBuilder.HumanizeControlName(part), part, ControlOptionKind.Button));
            else if (deviceType == "Mouse" || deviceType == "Gamepad")
            {
                ControlOptionKind kind = entry is Vector3Input.Source
                    ? ControlOptionKind.Vector3 : ControlOptionKind.Vector2;
                definitions.Add(new("Selection", null, kind));
            }
            return definitions;
        }
        if (KeybindBindingEntryAccess.HasMember(entry, "binding"))
            definitions.Add(new("Selection", null, ControlOptionKind.Button));
        return definitions;
    }

    private static string GetCurrentControlPath(object entry, string memberName)
    {
        if (memberName != null)
            return KeybindBindingEntryAccess.GetMember(entry, memberName) as string;
        return entry as string ?? KeybindBindingEntryAccess.GetMember(entry, "binding") as string;
    }

    private static string GetControlLabelForPath(string bindingPath, List<ControlOption> options)
    {
        if (string.IsNullOrWhiteSpace(bindingPath))
            return null;
        foreach (ControlOption option in options)
            if (string.Equals(option.BindingPath, bindingPath, StringComparison.OrdinalIgnoreCase))
                return option.Label;
        return null;
    }
}
