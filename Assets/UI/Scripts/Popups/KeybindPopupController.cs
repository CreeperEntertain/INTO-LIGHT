using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UIElements;
using ControlOption = KeybindControlOptionBuilder.ControlOption;
using ControlOptionKind = KeybindControlOptionBuilder.ControlOptionKind;

public static class KeybindPopupController
{
    private static readonly string[] ButtonDevices =
    {
        "Keyboard", "Mouse", "Gamepad"
    };

    private static readonly string[] Vector2Devices =
    {
        "Keyboard", "Mouse", "Gamepad", "Scroll", "Motion"
    };

    private static readonly string[] Vector3Devices =
    {
        "Keyboard", "Mouse", "Gamepad", "Motion"
    };


    private sealed class ControlField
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

    private sealed class ControlFieldDefinition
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

        string[] options = GetOptions(inputName, entry);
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
        selector.SetOptions(options, GetCurrentType(entry));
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

    private static void RefreshControlFields(VisualElement container, List<ControlField> fields, string deviceType, object entry, bool preserveCurrentSelection)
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
            List<ControlOption> options = KeybindControlOptionBuilder.GetAvailableControlOptions(deviceType, definition.Kind);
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

    private static string[] GetOptions(string inputName, object entry)
    {
        if (entry is string)
            return ButtonDevices;
        if (KeybindBindingEntryAccess.GetMember(entry, "useComposite") is bool)
        {
            string normalized = Normalize(inputName);
            if (normalized == "movehand")
                return Vector3Devices;
            return Vector2Devices;
        }
        if (KeybindBindingEntryAccess.GetMember(entry, "binding") is string)
            return ButtonDevices;
        return Array.Empty<string>();
    }

    private static string GetCurrentType(object entry)
    {
        string mode = KeybindBindingEntryAccess.GetMember(entry, "mode")?.ToString();
        if (string.Equals(mode, "Scroll", StringComparison.OrdinalIgnoreCase))
            return "Scroll";
        if (string.Equals(mode, "Tilt", StringComparison.OrdinalIgnoreCase))
            return "Motion";
        if (KeybindBindingEntryAccess.GetMember(entry, "useComposite") is bool composite && composite)
            foreach (string part in KeybindBindingEntryAccess.GetParts(entry))
            {
                string path = KeybindBindingEntryAccess.GetMember(entry, part) as string;
                string type = GetTypeFromPath(path);
                if (type != null)
                    return type;
            }

        string binding = entry as string ?? KeybindBindingEntryAccess.GetMember(entry, "binding") as string;
        return GetTypeFromPath(binding) ?? "Keyboard";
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

    private static string GetTypeFromPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return null;

        int end = path.IndexOf('>');
        if (!path.StartsWith("<", StringComparison.Ordinal) || end < 0)
            return null;

        string device = path.Substring(1, end - 1);
        string control = path.Substring(end + 1);
        if (control.IndexOf("/scroll", StringComparison.OrdinalIgnoreCase) >= 0)
            return "Scroll";
        if (device.Equals("Keyboard", StringComparison.OrdinalIgnoreCase))
            return "Keyboard";
        if (device.Equals("Mouse", StringComparison.OrdinalIgnoreCase))
            return "Mouse";
        if (device.Equals("Gamepad", StringComparison.OrdinalIgnoreCase))
            return "Gamepad";
        if (device.Equals("Sensor", StringComparison.OrdinalIgnoreCase))
            return "Motion";
        return null;
    }

    private static string Normalize(string value)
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
