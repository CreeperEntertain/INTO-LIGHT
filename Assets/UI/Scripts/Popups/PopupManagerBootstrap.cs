using UnityEngine;
using UnityEngine.UIElements;

[DefaultExecutionOrder(-1000)]
public class PopupManagerBootstrap : MonoBehaviour
{
    [SerializeField] private PanelSettings panelSettings;
    [SerializeField] private StyleSheetLibrary styleSheetLibrary;

    private void Awake()
        => PopupManager.Initialize(panelSettings, styleSheetLibrary);
}