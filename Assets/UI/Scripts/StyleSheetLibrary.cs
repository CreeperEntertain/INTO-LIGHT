using System;
using UnityEngine;
using UnityEngine.UIElements;

[CreateAssetMenu(fileName = "StyleSheetLibrary", menuName = "UI/Style Sheet Library")]
public class StyleSheetLibrary : ScriptableObject
{
    public const string StyleSheetFolderPath = "Assets/UI/Styles/Elements";

    [SerializeField]
    private StyleSheet[] styleSheets = Array.Empty<StyleSheet>();

    public StyleSheet[] StyleSheets => styleSheets;


    public void ApplyTo(VisualElement element)
    {
        if (element == null || styleSheets == null)
            return;
        foreach (StyleSheet styleSheet in styleSheets)
            if (styleSheet != null && !element.styleSheets.Contains(styleSheet))
                element.styleSheets.Add(styleSheet);
    }
}
