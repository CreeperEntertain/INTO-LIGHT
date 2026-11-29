using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UIElements;
using static KeybindPopupControlFieldBuilder;
using ControlOption = KeybindControlOptionBuilder.ControlOption;

public static class KeybindPopupController
{
   public static void Show(
        PlayerInput keybinds,
        string inputName,
        int bindingIndex,
        string title,
        VisualTreeAsset contentAsset,
        VisualTreeAsset rowAsset,
        Action onApplied)
    {
        if (keybinds == null)
            return;
        if (contentAsset == null || rowAsset == null)
        {
            Debug.LogError("Keybind popup UXML assets are not assigned.");
            return;
        }

        Array bindings = GetBindings(keybinds, inputName);
        if (bindings == null || bindingIndex < 0 || bindingIndex >= bindings.Length)
        {
            Debug.LogError($"Cannot find binding {bindingIndex} for '{inputName}'.");
            return;
        }

        object entry = bindings.GetValue(bindingIndex);
        if (entry == null)
            return;

        string[] options = KeybindDeviceTypeResolver.GetOptions(inputName, entry);
        if (options.Length == 0)
            return;

        TemplateContainer content = contentAsset.CloneTree();
        VisualElement rows = content.Q<VisualElement>("BindingRows");
        if (rows == null)
        {
            Debug.LogError("Keybind popup content is missing BindingRows.");
            return;
        }

        TemplateContainer row = rowAsset.CloneTree();
        DropdownSelector selector = row.Q<DropdownSelector>("BindingSelector");
        VisualElement controlFieldsContainer = row.Q<VisualElement>("ControlFields");
        Button recordButton = row.Q<Button>("RecordButton");
        if (selector == null || controlFieldsContainer == null || recordButton == null)
        {
            Debug.LogError("Keybind popup row needs BindingSelector, ControlFields and RecordButton.");
            return;
        }

        List<ControlField> controlFields = new();
        selector.SetOptions(options, KeybindDeviceTypeResolver.GetCurrentType(entry));
        RefreshControlFields(controlFieldsContainer, controlFields, selector.value, entry, true);
        selector.RegisterValueChangedCallback(evt =>
        {
            RefreshControlFields(controlFieldsContainer, controlFields, evt.newValue, entry, false);
        });
        rows.Add(row);
        string popupId = $"keybind-{Normalize(inputName)}-{bindingIndex}";
        PopupManager.ShowComplex(
            popupId, title, content,
            new PopupButton("Confirm", () =>
            {
                string selectedType = selector.value;
                if (!string.IsNullOrWhiteSpace(selectedType) && ApplySelectedControls(keybinds, inputName, bindingIndex, selectedType, controlFields))
                {
                    keybinds.RebuildActions();
                    onApplied?.Invoke();
                }
            }, () => false),
            new PopupButton("Cancel", null)
        );
    }

    private static bool ApplySelectedControls(PlayerInput keybinds, string inputName, int bindingIndex, string selectedType, List<ControlField> fields)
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

    private static Array GetBindings(PlayerInput keybinds, string inputName)
    {
        string fieldName = Normalize(inputName) switch
        {
            "resetkeybinds" => "resetKeybinds",
            "pause" => "pauseBindings",
            "movecursor" => "moveCursorBindings",
            "scroll" => "scrollBindings",
            "menuselect" => "menuSelectBindings",
            "menuback" => "menuBackBindings",
            "menucontext" => "menuContextBindings",
            "move" => "moveBindings",
            "jump" => "jumpBindings",
            "movecamera" => "moveCamera",
            "handmode" => "handModeBindings",
            "resetmotioncalibration" => "resetMotionCalibration",
            "movehand" => "moveHand",
            "grab" => "grabBindings",
            "pose1" => "pose1Bindings",
            "pose2" => "pose2Bindings",
            "pose3" => "pose3Bindings",
            "pose4" => "pose4Bindings",
            _ => null
        };
        if (fieldName == null)
            return null;

        FieldInfo field = typeof(PlayerInput).GetField(fieldName, KeybindBindingEntryAccess.InstanceFields);
        return field != null ? field.GetValue(keybinds) as Array : null;
    }

    private static bool ApplyDeviceType(PlayerInput keybinds, string inputName, int bindingIndex, string selectedType)
    {
        Array bindings = GetBindings(keybinds, inputName);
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

    public static string Normalize(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;
        System.Text.StringBuilder result = new(value.Length);
        foreach (char character in value)
            if (char.IsLetterOrDigit(character))
                result.Append(char.ToLowerInvariant(character));
        return result.ToString();
    }
}
