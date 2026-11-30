using System;
using System.Collections.Generic;
using System.Text;

public static class InputBindingDisplayDataBuilder
{
    public static InputBindingDisplayData[] CreateReleasableDisplayData(ReleasableButtonInput[] bindings)
    {
        List<InputBindingDisplayData> result = new();
        if (bindings == null)
            return result.ToArray();
        for (int i = 0; i < bindings.Length; i++)
            AddIndexedDisplayData(result, CreateSingleBindingDisplayData(bindings[i]?.binding), i);
        return result.ToArray();
    }

    public static InputBindingDisplayData[] CreateHoldableDisplayData(HoldableButtonInput[] bindings)
    {
        List<InputBindingDisplayData> result = new();
        if (bindings == null)
            return result.ToArray();
        for (int i = 0; i < bindings.Length; i++)
            AddIndexedDisplayData(result, CreateSingleBindingDisplayData(bindings[i]?.binding), i);
        return result.ToArray();
    }

    public static InputBindingDisplayData[] CreatePathDisplayData(string[] bindings)
    {
        List<InputBindingDisplayData> result = new();
        if (bindings == null)
            return result.ToArray();
        for (int i = 0; i < bindings.Length; i++)
            AddIndexedDisplayData(result, CreateSingleBindingDisplayData(bindings[i]), i);
        return result.ToArray();
    }

    public static InputBindingDisplayData[] CreateVector2DisplayData(Vector2Input.Source[] bindings)
    {
        List<InputBindingDisplayData> result = new();
        if (bindings == null)
            return result.ToArray();
        for (int i = 0; i < bindings.Length; i++)
        {
            Vector2Input.Source source = bindings[i];
            if (source == null)
                continue;
            if (source.mode == Vector2Input.SourceMode.Tilt)
            {
                AddIndexedDisplayData(result, new()
                {
                    ControlName = "Motion",
                    VisualType = InputBindingVisualType.Icon,
                    IconName = "motion-tilt"
                }, i);
                continue;
            }
            if (source.useComposite)
            {
                AddIndexedDisplayData(result, CreateCompositeDisplayData(
                    new[]
                    {
                        source.up,
                        source.left,
                        source.down,
                        source.right
                    },
                    InputBindingVisualType.IconCluster4
                ), i);
                continue;
            }

            AddIndexedDisplayData(result, CreateSingleBindingDisplayData(source.binding), i);
        }
        return result.ToArray();
    }

    public static InputBindingDisplayData[] CreateVector3DisplayData(Vector3Input.Source[] bindings)
    {
        List<InputBindingDisplayData> result = new();
        if (bindings == null)
            return result.ToArray();
        for (int i = 0; i < bindings.Length; i++)
        {
            Vector3Input.Source source = bindings[i];
            if (source == null)
                continue;
            if (source.mode == Vector3Input.SourceMode.Tilt)
            {
                AddIndexedDisplayData(result, new()
                {
                    ControlName = "Motion",
                    VisualType = InputBindingVisualType.Icon,
                    IconName = "motion-tilt"
                }, i);
                continue;
            }
            if (source.useComposite)
            {
                AddIndexedDisplayData(result, CreateCompositeDisplayData(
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
                ), i);
                continue;
            }

            AddIndexedDisplayData(result, CreateSingleBindingDisplayData(source.binding), i);
        }
        return result.ToArray();
    }



    private static InputBindingDisplayData CreateUnmappedDisplayData()
        => new()
        {
            ControlName = "UNMAPPED",
            VisualType = InputBindingVisualType.None
        };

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
            return CreateUnmappedDisplayData();
            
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
            return CreateUnmappedDisplayData();
        return new()
        {
            ControlName = InputNameUtility.GetDeviceDisplayName(device),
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
            if (control.Equals("backButton", StringComparison.OrdinalIgnoreCase))
                return "mouse-backward-button";
            if (control.Equals("forwardButton", StringComparison.OrdinalIgnoreCase))
                return "mouse-forward-button";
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
            ? InputNameUtility.GetDeviceDisplayName(commonDevice) : "Controls";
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

    private static void AddIndexedDisplayData(List<InputBindingDisplayData> result, InputBindingDisplayData data, int bindingIndex)
    {
        if (data == null)
            return;
        data.BindingIndex = bindingIndex;
        result.Add(data);
    }
}
