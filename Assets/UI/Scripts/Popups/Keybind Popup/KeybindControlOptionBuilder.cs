using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Layouts;

internal static class KeybindControlOptionBuilder
{
    internal enum ControlOptionKind
    {
        Button,
        Vector2,
        Vector3
    }

    internal sealed class ControlOption
    {
        public string Label { get; }
        public string BindingPath { get; }

        public ControlOption(string label, string bindingPath)
        {
            Label = label;
            BindingPath = bindingPath;
        }
    }


    internal static List<ControlOption> GetAvailableControlOptions(string deviceType, ControlOptionKind kind)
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
                if (device is Mouse mouse && (control == mouse.scroll || control.name == "press"))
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
    
    internal static string GetBindingPath(InputControl control, string deviceType)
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
                if (deviceType == "Mouse" && string.Equals(path, "press", StringComparison.OrdinalIgnoreCase))
                    continue;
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

    internal static string GetLayoutControlLabel(string deviceType, string path)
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

    internal static bool MatchesDeviceType(InputDevice device, string deviceType)
        => deviceType switch
        {
            "Keyboard" => device is Keyboard,
            "Mouse" => device is Mouse,
            "Gamepad" => device is Gamepad,
            _ => false
        };
    
    internal static string GetControlLabel(InputControl control)
    {
        string label = control.displayName;
        if (string.IsNullOrWhiteSpace(label) || string.Equals(label, control.name, StringComparison.OrdinalIgnoreCase))
            label = control.name;
        return HumanizeControlName(label);
    }

    internal static string HumanizeControlName(string value)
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
}
