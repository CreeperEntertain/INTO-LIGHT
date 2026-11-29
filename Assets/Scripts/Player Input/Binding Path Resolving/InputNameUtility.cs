using System;
using System.Text;
using UnityEngine.InputSystem;

public static class InputNameUtility
{
    public static string GetDeviceDisplayName(string device)
    {
        if (device.Equals("Keyboard", StringComparison.OrdinalIgnoreCase))
            return "Keyboard";
        if (device.Equals("Mouse", StringComparison.OrdinalIgnoreCase))
            return "Mouse";
        if (device.Equals("Gamepad", StringComparison.OrdinalIgnoreCase))
            return "Gamepad";
        return FormatDisplayWords(device);
    }

    public static string GetDeviceDisplayName(InputDevice device)
    {
        if (device is Keyboard)
            return "Keyboard";
        if (device is Mouse)
            return "Mouse";
        if (device is Gamepad)
            return "Gamepad";
        return GetDeviceDisplayName(device.layout);
    }

    public static string NormalizeInputName(string inputName)
    {
        if (string.IsNullOrWhiteSpace(inputName))
            return string.Empty;
        StringBuilder result = new(inputName.Length);
        foreach (char character in inputName)
            if (char.IsLetterOrDigit(character))
                result.Append(char.ToLowerInvariant(character));
        return result.ToString();
    }

    public static string FormatDisplayWords(string value)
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
}