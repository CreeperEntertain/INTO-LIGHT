using System;
using System.Collections.Generic;
using static KeybindBindingEntryAccess;
using static KeybindControlOptionBuilder;
using static KeybindPopupController;
using static KeybindPopupControlFieldBuilder;

internal static class KeybindBindingApplier
{
    internal static bool ApplySelectedControls(PlayerInput keybinds, string inputName, int bindingIndex, string selectedType, List<ControlField> fields)
    {
        if (selectedType == "Scroll" || selectedType == "Motion")
            return ApplyDeviceType(keybinds, inputName, bindingIndex, selectedType);
            
        Array bindings = GetBindings(keybinds, inputName);
        if (
            bindings == null ||
            bindingIndex < 0 || bindingIndex >= bindings.Length ||
            fields == null || fields.Count == 0
        )
            return false;

        object entry = bindings.GetValue(bindingIndex);
        if (entry == null)
            return false;

        List<string> selectedPaths = new();
        foreach (ControlField field in fields)
        {
            string selectedLabel = field.Selector.value;
            ControlOption selectedOption = null;
            foreach (ControlOption option in field.Options)
                if (string.Equals(option.Label, selectedLabel, StringComparison.Ordinal))
                {
                    selectedOption = option;
                    break;
                }
            if (selectedOption == null)
                return false;
            selectedPaths.Add(selectedOption.BindingPath);
        }
        if (entry is string)
        {
            bindings.SetValue(selectedPaths[0] ?? string.Empty, bindingIndex);
            return true;
        }
        if (entry is Vector2Input.Source || entry is Vector3Input.Source)
        {
            bool composite = fields.Count > 1;
            SetMember(entry, "useComposite", composite);
            if (composite)
            {
                SetMember(entry, "binding", string.Empty);
                for (int i = 0; i < fields.Count; i++)
                    SetMember(entry, fields[i].MemberName, selectedPaths[i] ?? string.Empty);
                SetEnumMember(entry, "mode", "Direction");
            }
            else
            {
                SetMember(entry, "binding", selectedPaths[0] ?? string.Empty);
                ClearCompositeMembers(entry);
                string mode = GetMember(entry, "mode")?.ToString();
                if (mode == "Tilt" || mode == "Scroll")
                    SetEnumMember(entry, "mode", "Direction");
            }
        }
        else if (!SetMember(entry, "binding", selectedPaths[0] ?? string.Empty))
            return false;

        bindings.SetValue(entry, bindingIndex);
        return true;
    }

    internal static bool ApplyDeviceType(PlayerInput keybinds, string inputName, int bindingIndex, string selectedType)
    {
        Array bindings = GetBindings(keybinds, inputName);
        if (bindings == null || bindingIndex < 0 || bindingIndex >= bindings.Length)
            return false;

        object entry = bindings.GetValue(bindingIndex);
        if (entry == null || (entry is not Vector2Input.Source && entry is not Vector3Input.Source))
            return false;

        string mode = selectedType == "Scroll"
            ? "Scroll" : "Tilt";
        if (!SetEnumMember(entry, "mode", mode))
            return false;

        SetMember(entry, "useComposite", false);
        SetMember(entry, "binding", selectedType == "Scroll" ? "<Mouse>/scroll" : string.Empty);
        ClearCompositeMembers(entry);
        bindings.SetValue(entry, bindingIndex);
        return true;
    }
}
