using System;

public static class KeybindDeviceTypeResolver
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


    public static string[] GetOptions(string inputName, object entry)
    {
        if (entry is string)
            return ButtonDevices;
        if (KeybindBindingEntryAccess.GetMember(entry, "useComposite") is bool)
        {
            string normalized = KeybindPopupController.Normalize(inputName);
            if (normalized == "movehand")
                return Vector3Devices;
            return Vector2Devices;
        }
        if (KeybindBindingEntryAccess.GetMember(entry, "binding") is string)
            return ButtonDevices;
        return Array.Empty<string>();
    }

    public static string GetCurrentType(object entry)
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
}
