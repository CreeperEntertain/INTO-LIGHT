
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.UIElements;

public static class KeybindPopupController
{
    private const BindingFlags InstanceFields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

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


    private enum ControlOptionKind
    {
        Button,
        Vector2,
        Vector3
    }

    private sealed class ControlOption
    {
        public string Label { get; }
        public string BindingPath { get; }

        public ControlOption(string label, string bindingPath)
        {
            Label = label;
            BindingPath = bindingPath;
        }
    }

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
        RefreshControlFields(controlFieldsContainer, controlFields, selector.value, entry);
        selector.RegisterValueChangedCallback(evt =>
        {
            RefreshControlFields( controlFieldsContainer, controlFields, evt.newValue, entry);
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

    private static void RefreshControlFields(VisualElement container, List<ControlField> fields, string deviceType, object entry)
    {
        fields.Clear();
        container.Clear();
        List<ControlFieldDefinition> definitions = GetControlFieldDefinitions(entry, deviceType);
        if (definitions.Count == 0)
        {
            container.style.display = DisplayStyle.None;
            return;
        }

        container.style.display = DisplayStyle.Flex;
        container.style.flexDirection = FlexDirection.Row;
        container.style.flexWrap = Wrap.NoWrap;
        foreach (ControlFieldDefinition definition in definitions)
        {
            List<ControlOption> options = GetAvailableControlOptions(deviceType, definition.Kind);
            if (options.Count == 0)
                continue;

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

            string currentPath = GetCurrentControlPath(entry, definition.MemberName);
            dropdown.SetOptions(labels, GetControlLabelForPath(currentPath, options));
            field.Add(label);
            field.Add(dropdown);
            container.Add(field);
            fields.Add(new ControlField(definition.MemberName, dropdown, options));
        }
        if (fields.Count == 0)
            container.style.display = DisplayStyle.None;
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
        if (entry is Vector2Input.Source vector2)
        {
            if (vector2.mode is Vector2Input.SourceMode.Tilt or Vector2Input.SourceMode.Scroll)
                return definitions;
            if (vector2.useComposite)
                foreach (string part in GetParts(entry))
                    definitions.Add(new( HumanizeControlName(part), part, ControlOptionKind.Button));
            else
                definitions.Add(new("Selection", null, ControlOptionKind.Vector2));
            return definitions;
        }
        if (entry is Vector3Input.Source vector3)
        {
            if (vector3.mode == Vector3Input.SourceMode.Tilt)
                return definitions;
            if (vector3.useComposite)
                foreach (string part in GetParts(entry))
                    definitions.Add(new(HumanizeControlName(part), part, ControlOptionKind.Button));
            else
                definitions.Add(new("Selection", null, ControlOptionKind.Vector3));
            return definitions;
        }
        if (HasMember(entry, "binding"))
            definitions.Add(new("Selection", null, ControlOptionKind.Button));
        return definitions;
    }

    private static List<ControlOption> GetAvailableControlOptions(string deviceType, ControlOptionKind kind)
    {
        List<ControlOption> controls = new();
        if (deviceType != "Keyboard" && deviceType != "Mouse" && deviceType != "Gamepad")
            return controls;
        foreach (InputDevice device in InputSystem.devices)
        {
            if (!MatchesDeviceType(device, deviceType))
                continue;
            foreach (InputControl control in device.allControls)
            {
                if (control == device || !MatchesControlKind(control, kind))
                    continue;
                AddControlOption(controls, GetControlLabel(control), GetBindingPath(control, deviceType));
            }
        }
        if (controls.Count == 0)
            AddControlsFromLayout(
                deviceType,
                deviceType,
                string.Empty,
                kind,
                controls,
                new HashSet<string>(StringComparer.OrdinalIgnoreCase),
                0);

        controls.Sort((a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Label, b.Label));
        return controls;
    }

    private static bool MatchesControlKind(InputControl control, ControlOptionKind kind)
        => kind switch
        {
            ControlOptionKind.Button => control is ButtonControl || control is AxisControl,
            ControlOptionKind.Vector2 => control is Vector2Control,
            ControlOptionKind.Vector3 => control is Vector3Control || control is Vector2Control,
            _ => false
        };

    private static string GetBindingPath(InputControl control, string deviceType)
    {
        string path = control.path;
        string relativePath = path;
        if (path.StartsWith("<", StringComparison.Ordinal))
        {
            int separator = path.IndexOf('>');
            if (separator >= 0)
                relativePath = path.Substring(separator + 1).TrimStart('/');
        }
        else if (path.StartsWith("/", StringComparison.Ordinal))
        {
            int separator = path.IndexOf('/', 1);
            if (separator >= 0)
                relativePath = path.Substring(separator + 1);
        }
        else
        {
            int separator = path.IndexOf('/');
            if (separator >= 0)
                relativePath = path.Substring(separator + 1);
        }
        return $"<{deviceType}>/{relativePath}";
    }

    private static void AddControlsFromLayout(
        string deviceType,
        string layoutName,
        string parentPath,
        ControlOptionKind kind,
        List<ControlOption> controls,
        HashSet<string> layoutStack,
        int depth)
    {
        if (depth > 12 || string.IsNullOrWhiteSpace(layoutName) || !layoutStack.Add(layoutName))
            return;
        InputControlLayout layout = InputSystem.LoadLayout(layoutName);
        if (layout != null)
            foreach (InputControlLayout.ControlItem item in layout.controls)
            {
                if (item.isModifyingExistingControl)
                    continue;
                string path = string.IsNullOrWhiteSpace(parentPath)
                    ? item.name : $"{parentPath}/{item.name}";
                if (IsSelectableLayout(item.layout, kind))
                    AddControlOption(controls, GetLayoutControlLabel(deviceType, path), $"<{deviceType}>/{path}");
                if (!string.IsNullOrWhiteSpace(item.layout))
                    AddControlsFromLayout(deviceType, item.layout, path, kind, controls, layoutStack, depth + 1);
            }
        layoutStack.Remove(layoutName);
    }

    private static bool IsSelectableLayout(string layoutName, ControlOptionKind kind)
    {
        if (string.IsNullOrWhiteSpace(layoutName))
            return false;
        return kind switch
        {
            ControlOptionKind.Button =>
                InputSystem.IsFirstLayoutBasedOnSecond(layoutName, "Button") ||
                InputSystem.IsFirstLayoutBasedOnSecond(layoutName, "Axis"),
            ControlOptionKind.Vector2 =>
                InputSystem.IsFirstLayoutBasedOnSecond(layoutName, "Vector2"),
            ControlOptionKind.Vector3 =>
                InputSystem.IsFirstLayoutBasedOnSecond(layoutName, "Vector3") ||
                InputSystem.IsFirstLayoutBasedOnSecond(layoutName, "Vector2"),
            _ => false
        };
    }

    private static string GetLayoutControlLabel(string deviceType, string path)
    {
        string label = InputControlPath.ToHumanReadableString($"<{deviceType}>/{path}", InputControlPath.HumanReadableStringOptions.OmitDevice);
        if (string.IsNullOrWhiteSpace(label))
            label = path.Replace('/', ' ');
        return HumanizeControlName(label);
    }

    private static void AddControlOption(List<ControlOption> controls, string label, string bindingPath)
    {
        if (string.IsNullOrWhiteSpace(label) || string.IsNullOrWhiteSpace(bindingPath))
            return;
        foreach (ControlOption existing in controls)
            if (string.Equals(existing.Label, label, StringComparison.OrdinalIgnoreCase))
                return;
        controls.Add(new ControlOption(label, bindingPath));
    }

    private static bool MatchesDeviceType(InputDevice device, string deviceType)
        => deviceType switch
        {
            "Keyboard" => device is Keyboard,
            "Mouse" => device is Mouse,
            "Gamepad" => device is Gamepad,
            _ => false
        };

    private static string GetControlLabel(InputControl control)
    {
        string label = control.displayName;
        if (string.IsNullOrWhiteSpace(label) || string.Equals(label, control.name, StringComparison.OrdinalIgnoreCase))
            label = control.name;
        return HumanizeControlName(label);
    }

    private static string GetCurrentControlPath(object entry, string memberName)
    {
        if (memberName != null)
            return GetMember(entry, memberName) as string;
        return entry as string ?? GetMember(entry, "binding") as string;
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

    private static bool HasMember(object target, string name)
    {
        if (target == null)
            return false;
        return
            target.GetType().GetField(name, InstanceFields) != null ||
            target.GetType().GetProperty(name, InstanceFields) != null;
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
            if (field.MemberName != null)
                if (!SetMember(entry, field.MemberName, selectedOption.BindingPath))
                    return false;
            else if (entry is string)
                entry = selectedOption.BindingPath;
            else
                if (!SetMember(entry, "binding", selectedOption.BindingPath))
                    return false;
        }
        if (entry is Vector2Input.Source vector2)
            vector2.useComposite = fields.Count > 1;
        if (entry is Vector3Input.Source vector3)
            vector3.useComposite = fields.Count > 1;
        bindings.SetValue(entry, bindingIndex);
        return true;
    }

    private static string HumanizeControlName(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;
        StringBuilder result = new(value.Length + 8);
        for (int i = 0; i < value.Length; i++)
        {
            char character = value[i];
            if (character is '/' or '_')
            {
                if (result.Length > 0 && result[result.Length - 1] != ' ')
                    result.Append(' ');
                continue;
            }
            if (char.IsUpper(character) && i > 0 && (char.IsLower(value[i - 1]) || char.IsDigit(value[i - 1])))
                result.Append(' ');
            result.Append(character);
        }
        string[] words = result.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < words.Length; i++)
        {
            if (
                string.Equals(words[i], "dpad", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(words[i], "d-pad", StringComparison.OrdinalIgnoreCase)
            )
            {
                words[i] = "D-pad";
                continue;
            }
            string lower = words[i].ToLowerInvariant();
            words[i] = char.ToUpperInvariant(lower[0]) + lower.Substring(1);
        }
        return string.Join(" ", words);
    }

    private static string GetCurrentControlLabel(object entry, string deviceType)
    {
        string binding = entry as string ?? GetMember(entry, "binding") as string;
        if (
            string.IsNullOrWhiteSpace(binding) &&
            GetMember(entry, "useComposite") is bool composite &&
            composite
        )
            foreach (string part in GetParts(entry))
            {
                binding = GetMember(entry, part) as string;
                if (!string.IsNullOrWhiteSpace(binding))
                    break;
            }
        if (string.IsNullOrWhiteSpace(binding))
            return null;
        string relativePath = binding;
        int separator = binding.IndexOf('>');
        if (separator >= 0)
            relativePath = binding.Substring(separator + 1).TrimStart('/');
        foreach (InputDevice device in InputSystem.devices)
        {
            if (!MatchesDeviceType(device, deviceType))
                continue;
            foreach (InputControl control in device.allControls)
                if (control.path.EndsWith("/" + relativePath, StringComparison.OrdinalIgnoreCase))
                    return GetControlLabel(control);
        }
        return GetLayoutControlLabel(deviceType, relativePath);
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

        FieldInfo field = typeof(PlayerInput).GetField(fieldName, InstanceFields);
        return field != null ? field.GetValue(keybinds) as Array : null;
    }

    private static string[] GetOptions(string inputName, object entry)
    {
        if (entry is string)
            return ButtonDevices;
        if (GetMember(entry, "useComposite") is bool)
        {
            string normalized = Normalize(inputName);
            if (normalized == "movehand")
                return Vector3Devices;
            return Vector2Devices;
        }
        if (GetMember(entry, "binding") is string)
            return ButtonDevices;
        return Array.Empty<string>();
    }

    private static string GetCurrentType(object entry)
    {
        string mode = GetMember(entry, "mode")?.ToString();
        if (string.Equals(mode, "Scroll", StringComparison.OrdinalIgnoreCase))
            return "Scroll";
        if (string.Equals(mode, "Tilt", StringComparison.OrdinalIgnoreCase))
            return "Motion";
        if (GetMember(entry, "useComposite") is bool composite && composite)
            foreach (string part in GetParts(entry))
            {
                string path = GetMember(entry, part) as string;
                string type = GetTypeFromPath(path);
                if (type != null)
                    return type;
            }

        string binding = entry as string ?? GetMember(entry, "binding") as string;
        return GetTypeFromPath(binding) ?? "Keyboard";
    }

    private static bool ApplyDeviceType(
        PlayerInput keybinds,
        string inputName,
        int bindingIndex,
        string selectedType)
    {
        Array bindings = GetBindings(keybinds, inputName);
        if (bindings == null || bindingIndex < 0 || bindingIndex >= bindings.Length)
            return false;

        object entry = bindings.GetValue(bindingIndex);
        if (entry == null)
            return false;
        if (selectedType == "Scroll" || selectedType == "Motion")
        {
            if (entry is string)
                return false;
            if (!SetEnumMember(entry, "mode", selectedType == "Scroll" ? "Scroll" : "Tilt"))
                return false;

            SetMember(entry, "useComposite", false);
            if (selectedType == "Scroll")
                SetMember(entry, "binding", "<Mouse>/scroll");
        }
        else if (entry is string path)
            entry = ReplaceDevice(path, selectedType);
        else
        {
            bool composite = GetMember(entry, "useComposite") is bool value && value;
            if (composite)
                foreach (string part in GetParts(entry))
                {
                    string component = GetMember(entry, part) as string;
                    if (!string.IsNullOrWhiteSpace(component))
                        SetMember(entry, part,
                            ReplaceDevice(component, selectedType));
                }
            else
            {
                string bindingPath = GetMember(entry, "binding") as string;
                if (string.IsNullOrWhiteSpace(bindingPath))
                    return false;
                SetMember(entry, "binding", ReplaceDevice(bindingPath, selectedType));
            }

            string mode = GetMember(entry, "mode")?.ToString();
            if (mode == "Scroll" || mode == "Tilt")
                SetEnumMember(entry, "mode", "Direction");
        }

        bindings.SetValue(entry, bindingIndex);
        return true;
    }

    private static string ReplaceDevice(string path, string device)
    {
        if (string.IsNullOrWhiteSpace(path))
            return path;

        int end = path.IndexOf('>');
        if (!path.StartsWith("<", StringComparison.Ordinal) || end < 0 || end + 1 >= path.Length || path[end + 1] != '/')
            return path;

        string control = path.Substring(end + 2);
        string layout = device switch
        {
            "Keyboard" => "Keyboard",
            "Mouse" => "Mouse",
            "Gamepad" => "Gamepad",
            _ => null
        };
        return layout == null ? path : $"<{layout}>/{control}";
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

    private static string[] GetParts(object entry)
    {
        return entry.GetType().GetField("forward", InstanceFields) != null
            ? new[] { "up", "down", "left", "right", "forward", "backward" }
            : new[] { "up", "down", "left", "right" };
    }

    private static object GetMember(object target, string name)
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

    private static bool SetMember(object target, string name, object value)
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

    private static bool SetEnumMember(
        object target, string name, string enumValue)
    {
        FieldInfo field = target?.GetType().GetField(name, InstanceFields);
        if (field == null || !field.FieldType.IsEnum)
            return false;

        object value = Enum.Parse(field.FieldType, enumValue, true);
        field.SetValue(target, value);
        return true;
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
