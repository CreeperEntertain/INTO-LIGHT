using UnityEngine;
using UnityEngine.UIElements;

[DefaultExecutionOrder(-1000)]
public class ToastManagerBootstrap : MonoBehaviour
{
    [SerializeField] private PanelSettings panelSettings;

    private void Awake()
        => ToastManager.Initialize(panelSettings);
}
