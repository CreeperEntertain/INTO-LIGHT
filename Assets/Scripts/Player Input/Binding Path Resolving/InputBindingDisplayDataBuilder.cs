using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine.InputSystem;

public static class InputBindingDisplayDataBuilder
{
    public static InputBindingDisplayData[] CreateReleasableDisplayData(ReleasableButtonInput[] bindings)
    {
        List<InputBindingDisplayData> result = new();
        if (bindings == null)
            return result.ToArray();
        foreach (ReleasableButtonInput binding in bindings)
        {
            InputBindingDisplayData data = CreateSingleBindingDisplayData(binding?.binding);
            if (data != null)
                result.Add(data);
        }
        return result.ToArray();
    }

    public static InputBindingDisplayData[] CreateHoldableDisplayData(HoldableButtonInput[] bindings)
    {
        List<InputBindingDisplayData> result = new();
        if (bindings == null)
            return result.ToArray();
        foreach (HoldableButtonInput binding in bindings)
        {
            InputBindingDisplayData data = CreateSingleBindingDisplayData(binding?.binding);
            if (data != null)
                result.Add(data);
        }
        return result.ToArray();
    }

    public static InputBindingDisplayData[] CreatePathDisplayData(string[] bindings)
    {
        List<InputBindingDisplayData> result = new();
        if (bindings == null)
            return result.ToArray();
        foreach (string binding in bindings)
        {
            InputBindingDisplayData data = CreateSingleBindingDisplayData(binding);
            if (data != null)
                result.Add(data);
        }
        return result.ToArray();
    }

    public static InputBindingDisplayData[] CreateVector2DisplayData(Vector2Input.Source[] bindings)
    {
        List<InputBindingDisplayData> result = new();
        if (bindings == null)
            return result.ToArray();
        foreach (Vector2Input.Source source in bindings)
        {
            if (source == null)
                continue;
            if (source.mode == Vector2Input.SourceMode.Tilt)
            {
                result.Add(new()
                {
                    ControlName = "Motion",
                    VisualType = InputBindingVisualType.Icon,
                    IconName = "motion-tilt"
                });
                continue;
            }
            if (source.useComposite)
            {
                result.Add(CreateCompositeDisplayData(
                    new[]
                    {
                        source.up,
                        source.left,
                        source.down,
                        source.right
                    },
                    InputBindingVisualType.IconCluster4
                ));
                continue;
            }

            InputBindingDisplayData data = CreateSingleBindingDisplayData(source.binding);
            if (data != null)
                result.Add(data);
        }
        return result.ToArray();
    }

    public static InputBindingDisplayData[] CreateVector3DisplayData(Vector3Input.Source[] bindings)
    {
        List<InputBindingDisplayData> result = new();
        if (bindings == null)
            return result.ToArray();
        foreach (Vector3Input.Source source in bindings)
        {
            if (source == null)
                continue;
            if (source.mode == Vector3Input.SourceMode.Tilt)
            {
                result.Add(new()
                {
                    ControlName = "Motion",
                    VisualType = InputBindingVisualType.Icon,
                    IconName = "motion-tilt"
                });
                continue;
            }
            if (source.useComposite)
            {
                result.Add(CreateCompositeDisplayData(
                    new[]
                    {
                        source.up,
                        source.down,
                        source.left,
                        source.right,
                        source.forward,
                        source.backward
                    },
                    InputBindingVisualType.IconCluster6
                ));
                continue;
            }

            InputBindingDisplayData data = CreateSingleBindingDisplayData(source.binding);
            if (data != null)
                result.Add(data);
        }
        return result.ToArray();
    }



    private static InputBindingDisplayData CreateCompositeDisplayData(string[] bindings, InputBindingVisualType visualType)
    {
        bool hasBinding = false;
        foreach (string binding in bindings)
            if (TryParseBindingPath(binding, out _, out _))
            {
                hasBinding = true;
                break;
            }
        if (!hasBinding)
            return null;
            
        string[] iconNames = new string[bindings.Length];
        for (int i = 0; i < bindings.Length; i++)
            iconNames[i] = GetBindingIconName(bindings[i]);
        return new()
        {
            ControlName = GetCompositeControlName(bindings),
            VisualType = visualType,
            IconNames = iconNames
        };
    }

    private static InputBindingDisplayData CreateSingleBindingDisplayData(string binding)
    {
        if (!TryParseBindingPath(binding, out string device, out string control))
            return null;
        return new()
        {
            ControlName = GetDeviceDisplayName(device),
            VisualType = InputBindingVisualType.Icon,
            IconName = GetBindingIconName(device, control)
        };
    }



    private static string GetBindingIconName(string binding)
    {
        if (!TryParseBindingPath(binding, out string device, out string control))
            return "empty";
        return GetBindingIconName(device, control);
    }

    private static string GetBindingIconName(string device, string control)
    {
        if (device.Equals("Mouse", StringComparison.OrdinalIgnoreCase))
        {
            if (control.Equals("delta", StringComparison.OrdinalIgnoreCase))
                return "mouse-delta";
            if (control.Equals("scroll", StringComparison.OrdinalIgnoreCase))
                return "mouse-scroll";
        }
        return CreateIconName(device, control);
    }

    private static string CreateIconName(string device, string control)
        => $"{ToKebabCase(device)}-{ToKebabCase(control)}";

    

    private static bool TryParseBindingPath(string binding, out string device, out string control)
    {
        device = null;
        control = null;
        if (string.IsNullOrWhiteSpace(binding))
            return false;

        int deviceStart = binding.IndexOf('<');
        int deviceEnd = binding.IndexOf('>');
        if (deviceStart < 0 || deviceEnd < 0)
            return false;

        int controlStart = binding.IndexOf('/', deviceEnd + 1);
        if (controlStart < 0 || controlStart >= binding.Length - 1)
            return false;

        device = binding.Substring(deviceStart + 1, deviceEnd - deviceStart - 1);
        control = binding.Substring(controlStart + 1);
        return !string.IsNullOrWhiteSpace(device) && !string.IsNullOrWhiteSpace(control);
    }

    private static string GetBindingLabel(string binding)
    {
        if (!TryParseBindingPath(binding, out string device, out string control))
            return string.Empty;
        if (device.Equals("Keyboard", StringComparison.OrdinalIgnoreCase))
            return FormatKeyboardKey(control);
        return FormatDisplayWords(control).ToUpperInvariant();
    }

    private static string GetCompositeControlName(string[] bindings)
    {
        string commonDevice = null;
        foreach (string binding in bindings)
        {
            if (!TryParseBindingPath(binding, out string device, out _))
                continue;
            if (commonDevice == null)
            {
                commonDevice = device;
                continue;
            }
            if (!commonDevice.Equals(device, StringComparison.OrdinalIgnoreCase))
                return "Mixed Controls";
        }
        return commonDevice != null
            ? GetDeviceDisplayName(commonDevice) : "Controls";
    }

    private static string GetDeviceDisplayName(string device)
    {
        if (device.Equals("Keyboard", StringComparison.OrdinalIgnoreCase))
            return "Keyboard";
        if (device.Equals("Mouse", StringComparison.OrdinalIgnoreCase))
            return "Mouse";
        if (device.Equals("Gamepad", StringComparison.OrdinalIgnoreCase))
            return "Gamepad";
        return FormatDisplayWords(device);
    }

    private static string GetDeviceDisplayName(InputDevice device)
    {
        if (device is Keyboard)
            return "Keyboard";
        if (device is Mouse)
            return "Mouse";
        if (device is Gamepad)
            return "Gamepad";
        return GetDeviceDisplayName(device.layout);
    }



    private static string FormatKeyboardKey(string control)
        => control.ToLowerInvariant() switch
        {
            "space" => "SPACE",
            "enter" => "ENTER",
            "escape" => "ESC",
            "tab" => "TAB",
            "backspace" => "BACK",
            "delete" => "DEL",

            "leftctrl" or "leftcontrol" => "L CTRL",
            "rightctrl" or "rightcontrol" => "R CTRL",
            "leftshift" => "L SHIFT",
            "rightshift" => "R SHIFT",
            "leftalt" => "L ALT",
            "rightalt" => "R ALT",
            "leftmeta" => "L META",
            "rightmeta" => "R META",

            "uparrow" => "↑",
            "downarrow" => "↓",
            "leftarrow" => "←",
            "rightarrow" => "→",

            "pageup" => "PG UP",
            "pagedown" => "PG DN",
            "home" => "HOME",
            "end" => "END",

            _ => FormatDisplayWords(control).ToUpperInvariant()
        };
    
    private static string FormatDisplayWords(string value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;
        StringBuilder result = new();
        for (int i = 0; i < value.Length; i++)
        {
            char character = value[i];
            if (character is '/' or '_' or '-')
            {
                if (result.Length > 0 && result[result.Length - 1] != ' ')
                    result.Append(' ');
                continue;
            }
            if (char.IsUpper(character) && i > 0 && (char.IsLower(value[i - 1]) || char.IsDigit(value[i - 1])))
                result.Append(' ');
            result.Append(character);
        }
        return result.ToString().Trim();
    }

    private static string ToKebabCase(string value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;
        StringBuilder result = new();
        for (int i = 0; i < value.Length; i++)
        {
            char character = value[i];
            if (character is '/' or '_' or '-' or ' ')
            {
                if (result.Length > 0 && result[result.Length - 1] != '-')
                    result.Append('-');
                continue;
            }
            if (char.IsUpper(character) && i > 0 && (char.IsLower(value[i - 1]) || char.IsDigit(value[i - 1])))
                result.Append('-');
            result.Append(char.ToLowerInvariant(character));
        }
        return result.ToString().Trim('-');
    }
}
