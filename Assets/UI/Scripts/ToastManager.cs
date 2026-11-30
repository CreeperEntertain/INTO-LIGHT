using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public static class ToastManager
{
    private const int SortingOrder = 1000;
    private const float FadeDuration = 1.0f;
    private const float ToastSpacing = 8.0f;
    private const float LeftOffset = 20.0f;
    private const float TopOffset = 20.0f;
    private const float ShadowOffset = 2.0f;

    private static readonly List<Toast> toasts = new();

    private static GameObject host;
    private static UIDocument document;
    private static VisualElement root;

    private static bool IsInitialized
        => host != null && document != null && root != null;


    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        toasts.Clear();
        if (host != null)
            Object.Destroy(host);
        host = null;
        document = null;
        root = null;
    }

    public static void Show(string text, float seconds)
    {
        if (string.IsNullOrEmpty(text) || seconds <= 0.0f)
            return;
        if (!EnsureInitialized())
        {
            Debug.LogError("ToastManager could not find PanelSettings.");
            return;
        }

        Toast toast = new(text, seconds);
        toasts.Add(toast);
        root.Add(toast.container);
    }

    private static bool EnsureInitialized()
    {
        if (IsInitialized)
            return true;
        
        PanelSettings settings = null;
        UIDocument[] documents = Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None);
        foreach (UIDocument existingDocument in documents)
            if (existingDocument.panelSettings != null)
            {
                settings = existingDocument.panelSettings;
                break;
            }
        if (settings == null)
        {
            PanelSettings[] settingsAssets = Resources.FindObjectsOfTypeAll<PanelSettings>();
            if (settingsAssets.Length > 0)
                settings = settingsAssets[0];
        }
        if (settings == null)
            return false;
        
        host = new GameObject("Toast UI");
        Object.DontDestroyOnLoad(host);

        document = host.AddComponent<UIDocument>();
        document.panelSettings = settings;
        document.sortingOrder = SortingOrder;

        root = document.rootVisualElement;
        root.pickingMode = PickingMode.Ignore;
        root.style.position = Position.Absolute;
        root.style.left = 0;
        root.style.top = 0;
        root.style.right = 0;
        root.style.bottom = 0;
        root.style.overflow = Overflow.Hidden;

        host.AddComponent<ToastUpdater>();

        return true;
    }

    private static void UpdateToasts(float deltaTime)
    {
        float targetY = TopOffset;
        for (int i = toasts.Count - 1; i >= 0; i--)
        {
            Toast toast = toasts[i];
            toast.elapsed += deltaTime;

            float remaining = toast.duration - toast.elapsed;
            float fadeIn = Mathf.Clamp01(toast.elapsed / FadeDuration);
            float fadeOut = Mathf.Clamp01(remaining / FadeDuration);
            float targetOpacity = Mathf.Min(fadeIn, fadeOut);

            toast.opacity = Mathf.MoveTowards(toast.opacity, targetOpacity, deltaTime / FadeDuration);

            toast.y = Mathf.Lerp(toast.y, targetY, Mathf.Clamp01(deltaTime / FadeDuration));

            toast.container.style.top = toast.y;
            toast.container.style.opacity = toast.opacity;

            targetY += toast.height + ToastSpacing;
            if (remaining <= 0.0f && toast.opacity <= 0.0f)
            {
                toast.container.RemoveFromHierarchy();
                toasts.RemoveAt(i);
            }
        }
    }


    private sealed class Toast
    {
        public readonly VisualElement container;
        public readonly float duration;
        public readonly float height;

        public float elapsed;
        public float opacity;
        public float y;

        public Toast(string text, float seconds)
        {
            duration = seconds;
            height = 32.0f;
            y = Screen.height;

            container = new() { pickingMode = PickingMode.Ignore };
            container.style.position = Position.Absolute;
            container.style.left = LeftOffset;
            container.style.top = y;
            container.style.height = height;
            container.style.maxWidth = Screen.width * 0.6f;
            container.style.flexDirection = FlexDirection.Row;
            container.style.alignItems = Align.Center;
            container.style.opacity = 0;
        
            Label shadow = new(text) { pickingMode = PickingMode.Ignore };
            shadow.pickingMode = PickingMode.Ignore;
            shadow.style.position = Position.Absolute;
            shadow.style.left = ShadowOffset;
            shadow.style.top = ShadowOffset;
            shadow.style.color = Color.black;
            shadow.style.unityFontStyleAndWeight = FontStyle.Bold;
            shadow.style.whiteSpace = WhiteSpace.Normal;

            Label label = new(text) { pickingMode = PickingMode.Ignore };
            label.style.color = Color.white;
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            label.style.whiteSpace = WhiteSpace.Normal;

            container.Add(shadow);
            container.Add(label);
        }
    }

    private sealed class ToastUpdater : MonoBehaviour
    {
        private void Update()
            => UpdateToasts(Time.unscaledDeltaTime);
    }
}
