using System;
using System.Collections.Generic;
using static KeybindControlOptionBuilder;
using static KeybindPopupControlFieldBuilder;

internal static class KeybindBindingApplier
{
    internal static bool ApplySelectedControls(PlayerInput keybinds, string inputName, int bindingIndex, string selectedType, List<ControlField> fields)
    {
        if (selectedType == "Scroll" || selectedType == "Motion")
            return ApplyDeviceType(keybinds, inputName, bindingIndex, selectedType);
        Array bindings = KeybindPopupController.GetBindings(keybinds, inputName);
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
                if (string.Equals(option.Label, selectedLabel, StringComparison.Ordinal)) selectedOption = option;
                    break;
        }
        if (entry is string)
        {
            bindings.SetValue(selectedPaths[0] ?? string.Empty, bindingIndex);
            return true;
        }
        if (entry is Vector2Input.Source || entry is Vector3Input.Source)
        {
            bool composite = fields.Count > 1;
            KeybindBindingEntryAccess.SetMember(entry, "useComposite", composite);
            if (composite)
            {
                KeybindBindingEntryAccess.SetMember(entry, "binding", string.Empty);
                for (int i = 0; i < fields.Count; i++)
                    KeybindBindingEntryAccess.SetMember(entry, fields[i].MemberName, selectedPaths[i] ?? string.Empty);
                KeybindBindingEntryAccess.SetEnumMember(entry, "mode", "Direction");
            }
            else
            {
                KeybindBindingEntryAccess.SetMember(entry, "binding", selectedPaths[0] ?? string.Empty);
                KeybindBindingEntryAccess.ClearCompositeMembers(entry);
                string mode = KeybindBindingEntryAccess.GetMember(entry, "mode")?.ToString();
                if (mode == "Tilt" || mode == "Scroll")
                    KeybindBindingEntryAccess.SetEnumMember(entry, "mode", "Direction");
            }
        }
        else if (!KeybindBindingEntryAccess.SetMember(entry, "binding", selectedPaths[0] ?? string.Empty))
            return false;
        bindings.SetValue(entry, bindingIndex);
        return true;
    }

    internal static bool ApplyDeviceType(PlayerInput keybinds, string inputName, int bindingIndex, string selectedType)
    {
        Array bindings = KeybindPopupController.GetBindings(keybinds, inputName);
        if (bindings == null || bindingIndex < 0 || bindingIndex >= bindings.Length)
            return false;

        object entry = bindings.GetValue(bindingIndex);
        if (entry == null || (entry is not Vector2Input.Source && entry is not Vector3Input.Source))
            return false;
        string mode = selectedType == "Scroll"
            ? "Scroll" : "Tilt";
        if (!KeybindBindingEntryAccess.SetEnumMember(entry, "mode", mode))
            return false;
        KeybindBindingEntryAccess.SetMember(entry, "useComposite", false);
        KeybindBindingEntryAccess.SetMember(entry, "binding", selectedType == "Scroll" ? "<Mouse>/scroll" : string.Empty);
        KeybindBindingEntryAccess.ClearCompositeMembers(entry);
        bindings.SetValue(entry, bindingIndex);
        return true;
    }
}
