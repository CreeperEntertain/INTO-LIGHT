using System;
using UnityEngine;
using UnityEngine.UIElements;

[DefaultExecutionOrder(-1000)]
public class PopupManagerBootstrap : MonoBehaviour
{
    [SerializeField] private PanelSettings panelSettings;
    [SerializeField] private StyleSheetLibrary styleSheetLibrary;
    [SerializeField] private PlayerInput keybinds; 

    private void Awake()
        => PopupManager.Initialize(panelSettings, styleSheetLibrary);

    private void OnEnable()
        => PopupManager.UnhandledPauseBinding += HandleUnhandledPauseBinding;

    private void OnDisable()
        => PopupManager.UnhandledPauseBinding -= HandleUnhandledPauseBinding;

    private void LateUpdate()
    {
        if (keybinds != null && keybinds.Pause?.WasPressedThisFrame() == true)
                PopupManager.HandlePauseBinding();
    }

    private static void HandleUnhandledPauseBinding()
    {
        
    }
}