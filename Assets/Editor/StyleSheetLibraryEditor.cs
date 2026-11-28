using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

[CustomEditor(typeof(StyleSheetLibrary))]
public sealed class StyleSheetLibraryEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.Space();
        if (!GUILayout.Button("Refresh from Assets/UI/Styles/Elements"))
            return;
        
        string[] guids = AssetDatabase.FindAssets("t:StyleSheet", new[] { StyleSheetLibrary.StyleSheetFolderPath });
        List<StyleSheet> foundStyleSheets = new();
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            StyleSheet styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(path);
            if (styleSheet != null && !foundStyleSheets.Contains(styleSheet))
                foundStyleSheets.Add(styleSheet);
        }
        foundStyleSheets.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));

        SerializedObject serialized = new(target);
        SerializedProperty array = serialized.FindProperty("styleSheets");
        array.arraySize = foundStyleSheets.Count;
        for (int i = 0; i < foundStyleSheets.Count; i++)
            array.GetArrayElementAtIndex(i).objectReferenceValue = foundStyleSheets[i];
        
        serialized.ApplyModifiedProperties();
        EditorUtility.SetDirty(target);
        AssetDatabase.SaveAssets();
    }
}
