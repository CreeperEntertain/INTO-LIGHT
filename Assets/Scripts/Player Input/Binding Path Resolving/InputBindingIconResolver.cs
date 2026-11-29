
using System;
using UnityEngine;

public static class InputBindingIconResolver
{
    public static void Resolve(InputBindingDisplayData data, InputIconLibrary inputIconLibrary)
    {
        data.EmptyIcon = inputIconLibrary != null
            ? inputIconLibrary.ResolveIcon("empty", out _) : null;
        if (data.VisualType is InputBindingVisualType.IconCluster4 or InputBindingVisualType.IconCluster6)
        {
            if (data.IconNames == null)
                data.IconNames = Array.Empty<string>();
            data.Icons = new UnityEngine.Object[data.IconNames.Length];
            for (int i = 0; i < data.IconNames.Length; i++)
            {
                string resolvedName = data.IconNames[i];
                if (inputIconLibrary != null)
                    data.Icons[i] = inputIconLibrary.ResolveIcon(data.IconNames[i], out resolvedName);
                data.IconNames[i] = resolvedName;
            }
            return;
        }

        string iconName = data.IconName;
        if (inputIconLibrary != null)
            data.Icon = inputIconLibrary.ResolveIcon(data.IconName, out iconName);
        data.IconName = iconName;
    }
}
