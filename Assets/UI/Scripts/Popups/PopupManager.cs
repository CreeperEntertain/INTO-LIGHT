using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public static class PopupManager
{
    private const int SortingOrder = 1000;

    public static event Action UnhandledPauseBinding;

    private static readonly Dictionary<string, PopupBox> popups = new();
    private static readonly Dictionary<string, ComplexPopupBox> complexPopups = new();

    private static PanelSettings panelSettings;
    private static StyleSheetLibrary styleSheetLibrary;

    private static GameObject host;
    private static UIDocument document;
    private static VisualElement root;

    private static bool IsInitialized
        => host != null && document != null && root != null;

    public static bool IsAnyOpen
        => GetTopmostOpenPopup() != null;
    

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatistics()
    {
        UnhandledPauseBinding = null;

        popups.Clear();
        complexPopups.Clear();

        panelSettings = null;
        styleSheetLibrary = null;

        host = null;
        document = null;
        root = null;
    }


    public static void Initialize(PanelSettings settings, StyleSheetLibrary library)
    {
        if (settings == null)
        {
            Debug.LogError("PopupManager requires PanelSettings and a popup stylesheet.");
            return;
        }
        if (IsInitialized)
            return;

        popups.Clear();
        complexPopups.Clear();
        panelSettings = settings;
        styleSheetLibrary = library;
        CreateHost();
    }

    private static void CreateHost()
    {
        host = new("Popup UI");
        UnityEngine.Object.DontDestroyOnLoad(host);

        document = host.AddComponent<UIDocument>();
        document.panelSettings = panelSettings;
        document.sortingOrder = SortingOrder;

        root = document.rootVisualElement;
        if (styleSheetLibrary != null)
            styleSheetLibrary.ApplyTo(root);
        if (root.panel != null)
            AddDropdownStyles(root.panel.visualTree);
        else
            root.RegisterCallback<AttachToPanelEvent>(OnRootAttached);
    }

    private static void OnRootAttached(AttachToPanelEvent evt)
    {
        if (evt.currentTarget is VisualElement attachedRoot)
            attachedRoot.UnregisterCallback<AttachToPanelEvent>(OnRootAttached);
        if (evt.destinationPanel != null)
            AddDropdownStyles(evt.destinationPanel.visualTree);
    }

    private static void AddDropdownStyles(VisualElement panelRoot)
    {
        if (styleSheetLibrary != null)
            styleSheetLibrary.ApplyTo(panelRoot);
    }

    private static bool EnsureInitialized()
    {
        if (IsInitialized)
            return true;
        if (host != null)
            UnityEngine.Object.Destroy(host);

        host = null;
        document = null;
        root = null;
        popups.Clear();
        complexPopups.Clear();

        CreateHost();
        return IsInitialized;
    }


    public static void HandlePauseBinding()
    {
        if (CloseTopmost())
            return;
        UnhandledPauseBinding?.Invoke();
    }


    public static void Show(string id, string title, string description, params PopupButton[] buttons)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            Debug.LogError("PopupManager.Show requires a unique popup ID.");
            return;
        }
        if (!EnsureInitialized())
            return;
        if (!popups.TryGetValue(id, out PopupBox popup))
        {
            popup = new();
            popups.Add(id, popup);
            root.Add(popup);
        }
        else if (popup.IsOpen)
        {
            popup.BringToFront();
            return;
        }
        popup.Show(title, description, buttons);
    }

    public static void ShowComplex(string id, string title, string description, params PopupButton[] buttons)
    {
        if (!CanShowComplex(id))
            return;
        ComplexPopupBox popup = GetComplexPopup(id);
        if (popup == null || popup.IsOpen)
        {
            popup?.BringToFront();
            return;
        }
        popup.Show(title, description, buttons);
    }

    public static void ShowComplex(string id, string title, VisualElement content, params PopupButton[] buttons)
    {
        if (!CanShowComplex(id))
            return;
        ComplexPopupBox popup = GetComplexPopup(id);
        if (popup == null || popup.IsOpen)
        {
            popup?.BringToFront();
            return;
        }
        popup.Show(title, content, buttons);
    }

    public static void ShowComplex(string id, string title, UIDocument content, params PopupButton[] buttons)
        => ShowComplex(id, title, content != null ? content.rootVisualElement : null, buttons);
    
    private static bool CanShowComplex(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            Debug.LogError("PopupManager.ShowComplex requires a unique popup ID.");
            return false;
        }
        return EnsureInitialized();
    }

    private static ComplexPopupBox GetComplexPopup(string id)
    {
        if (complexPopups.TryGetValue(id, out ComplexPopupBox existing))
            return existing;
        ComplexPopupBox popup = new();
        complexPopups.Add(id, popup);
        root.Add(popup);
        return popup;
    }
    
    public static void SetComplexPopupButtonEnabled(string id, string buttonText, bool enabled)
    {
        if (complexPopups.TryGetValue(id, out ComplexPopupBox popup))
            popup.SetButtonEnabled(buttonText, enabled);
    }

    public static void SetComplexPopupOnClosed(string id, Action callback)
    {
        if (complexPopups.TryGetValue(id, out ComplexPopupBox popup))
            popup.OnClosed = callback;
    }


    public static void CloseAll()
    {
        foreach (PopupBox popup in popups.Values)
            popup.Hide();
        foreach (ComplexPopupBox complexPopup in complexPopups.Values)
            complexPopup.Hide();
    }

    public static bool CloseTopmost()
    {
        VisualElement popup = GetTopmostOpenPopup();
        if (popup is PopupBox simplePopup)
            simplePopup.Hide();
        else if (popup is ComplexPopupBox complexPopup)
            complexPopup.Hide();
        else
            return false;
        return true;
    }

    private static VisualElement GetTopmostOpenPopup()
    {
        if (!IsInitialized)
            return null;
        
        VisualElement topmost = null;
        foreach (VisualElement child in root.Children())
            if (
                (child is PopupBox popup && popup.IsOpen) ||
                (child is ComplexPopupBox complexPopup && complexPopup.IsOpen)
            )
                topmost = child;

        return topmost;
    }
}
