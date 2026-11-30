using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using System.Reflection;


#if UNITY_EDITOR
using UnityEditor;
#endif

[CreateAssetMenu(fileName = "KeybindCenter", menuName = "Input/Keybind Center")]
public class KeybindCenter : ScriptableObject
{
    public const string PresetFolderPath = "Assets/ScriptableObjects/Input/Presets";
    public const string KeybindsAssetPath = "Assets/ScriptableObjects/Input/Keybinds.asset";

    [SerializeField] private PlayerInput[] presets = Array.Empty<PlayerInput>();

    private Dictionary<string, PlayerInput> presetsByName;

    public IReadOnlyList<PlayerInput> Presets
        => presets ?? Array.Empty<PlayerInput>();


    private void OnEnable()
        => presetsByName = null;

    private void OnValidate()
        => presetsByName = null;
    

    public PlayerInput GetPreset(string presetName)
        => TryGetPreset(presetName, out PlayerInput preset)
            ? preset : null;
    
    public bool TryGetPreset(string presetName, out PlayerInput preset)
    {
        EnsurePresetLookup();
        if (string.IsNullOrWhiteSpace(presetName))
        {
            preset = null;
            return false;
        }
        return presetsByName.TryGetValue(presetName.Trim(), out preset);
    }

    private void EnsurePresetLookup()
    {
        if (presetsByName != null)
            return;
        
        presetsByName = new(StringComparer.OrdinalIgnoreCase);
        if (presets == null)
            return;
        foreach (PlayerInput preset in presets)
        {
            if (preset == null || string.IsNullOrWhiteSpace(preset.name))
                continue;
            if (!presetsByName.ContainsKey(preset.name))
                presetsByName.Add(preset.name, preset);
        }
    }

    public bool ApplyPreset(PlayerInput target, PlayerInput preset)
    {
        if (target == null || preset == null || target == preset)
            return false;
        
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        FieldInfo resetBindingsField = typeof(PlayerInput).GetField("resetKeybinds", flags);
        FieldInfo iconLibraryField = typeof(PlayerInput).GetField("inputIconLibrary", flags);
        if (resetBindingsField == null || iconLibraryField == null)
        {
            Debug.LogError("Could not find fields required to preserve reset controls and icons.", this);
            return false;
        }

        HoldableButtonInput[] resetBindings = CloneHoldableBindings((HoldableButtonInput[])resetBindingsField.GetValue(target));
        object iconLibrary = iconLibraryField.GetValue(target);
        foreach (FieldInfo field in typeof(PlayerInput).GetFields(flags))
        {
            if (field.IsStatic || field.Name is "resetKeybinds" or "inputIconLibrary" || field.DeclaringType != typeof(PlayerInput))
                continue;
            
            object value = field.GetValue(preset);
            if (value is Array sourceArray)
            {
                Array clone = (Array)sourceArray.Clone();
                for (int i = 0; i < clone.Length; i++)
                    if (clone.GetValue(i) is object item && !item.GetType().IsValueType && item is not string)
                        clone.SetValue(typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(item, null), i);
                value = clone;
            }

            field.SetValue(target, value);
        }

        resetBindingsField.SetValue(target, resetBindings);
        iconLibraryField.SetValue(target, iconLibrary);
        target.RebuildActions();
        return true;
    }

    private static HoldableButtonInput[] CloneHoldableBindings(HoldableButtonInput[] source)
    {
        if (source == null)
            return null;
        
        HoldableButtonInput[] clone = new HoldableButtonInput[source.Length];
        for (int i = 0; i < source.Length; i++)
        {
            HoldableButtonInput binding = source[i];
            clone[i] = binding == null
                ? null : new()
                {
                    binding = binding.binding,
                    pressTime = binding.pressTime
                };
        }

        return clone;
    }


    public bool SaveKeybinds()
    {
        try
        {
            PlayerInput keybinds = FindActiveKeybinds();
            if (keybinds == null)
                return false;
            
            string path = GetKeybindsPath();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, JsonUtility.ToJson(keybinds, true));
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError($"Failed to save keybinds: {exception.Message}", this);
            return false;
        }
    }

    public bool RestoreKeybinds()
    {
        try
        {
            string path = GetKeybindsPath();
            if (!File.Exists(path))
                return false;

            PlayerInput keybinds = FindActiveKeybinds();
            if (keybinds == null)
                return false;

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            string[] protectedNames = { "inputIconLibrary", "resetKeybinds", "saveKeybinds" };
            FieldInfo[] protectedFields = new FieldInfo[protectedNames.Length];
            object[] protectedValues = new object[protectedNames.Length];
            for (int i = 0; i < protectedNames.Length; i++)
            {
                protectedFields[i] = typeof(PlayerInput).GetField(protectedNames[i], flags);
                if (protectedFields[i] == null)
                    return false;
                protectedValues[i] = protectedFields[i].GetValue(keybinds);
            }

            string json = File.ReadAllText(path);
            JsonUtility.FromJsonOverwrite(json, keybinds);
            for (int i = 0; i < protectedFields.Length; i++)
                protectedFields[i].SetValue(keybinds, protectedValues[i]);
            
            keybinds.RebuildActions();
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError($"Failed to restore keybinds: {exception.Message}", this);
            return false;
        }
    }

    private static PlayerInput FindActiveKeybinds()
    {
        foreach (PlayerInput input in Resources.FindObjectsOfTypeAll<PlayerInput>())
            if (input != null && input.name == "Keybinds")
                return input;
        return null;
    }

    private static string GetKeybindsPath()
        => Path.GetFullPath(Path.Combine(
            Application.persistentDataPath,
            "..",
            "..",
            "INTO LIGHT",
            "keybinds.json"
        ));


#if UNITY_EDITOR

    public void RefreshPresets()
    {
        if (!AssetDatabase.IsValidFolder(PresetFolderPath))
        {
            Debug.LogError($"Preset folder not found: {PresetFolderPath}", this);
            return;
        }

        string[] guids = AssetDatabase.FindAssets("t:PlayerInput", new[] { PresetFolderPath });
        List<PlayerInput> foundPresets = new();
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            PlayerInput preset = AssetDatabase.LoadAssetAtPath<PlayerInput>(path);
            if (preset != null && !foundPresets.Contains(preset))
                foundPresets.Add(preset);
        }
        foundPresets.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));

        presets = foundPresets.ToArray();
        presetsByName = null;

        EditorUtility.SetDirty(this);
        AssetDatabase.SaveAssets();
    }

    public bool ReplaceKeybinds(PlayerInput preset)
    {
        if (preset == null)
        {
            Debug.LogError("Cannot apply a null keybind preset.", this);
            return false;
        }

        PlayerInput keybinds = AssetDatabase.LoadAssetAtPath<PlayerInput>(KeybindsAssetPath);
        if (keybinds == null)
        {
            Debug.LogError($"Keybinds asset not found: {KeybindsAssetPath}", this);
            return false;
        }
        if (preset == keybinds)
        {
            Debug.LogWarning("Cannot replace Keybinds with itself.", this);
            return false;
        }

        SerializedObject source = new(preset);
        SerializedObject destination = new(keybinds);
        source.Update();
        destination.Update();
        Undo.RecordObject(keybinds, $"Apply Keybind Preset: {preset.name}");
        SerializedProperty property = source.GetIterator();
        bool enterChildren = true;

        while (property.NextVisible(enterChildren))
        {
            enterChildren = false;
            if (property.depth != 0)
                continue;
            
            string path = property.propertyPath;
            if (
                path.StartsWith("m_", StringComparison.Ordinal) ||
                path == "inputIconLibrary" ||
                path == "resetKeybinds"
            )
                continue;
            if (destination.FindProperty(path) != null)
                destination.CopyFromSerializedProperty(property);
        }

        destination.ApplyModifiedProperties();
        EditorUtility.SetDirty(keybinds);
        keybinds.RebuildActions();
        AssetDatabase.SaveAssets();
        Debug.Log($"Applied '{preset.name}' to Keybinds.", keybinds);
        return true;
    }

#endif
}
