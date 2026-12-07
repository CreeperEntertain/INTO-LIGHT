using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(Light))]
public class RealtimeLightingPreviewer : MonoBehaviour
{
    private Light previewLight;

    private void OnEnable()
    {
        previewLight = GetComponent<Light>();
        UpdateLight();
    }

    private void Update()
        => UpdateLight();

    private void UpdateLight()
    {
        if (previewLight == null)
            return;
        previewLight.enabled = !Application.isPlaying && LightmapSettings.lightmaps.Length == 0;
    }
}
