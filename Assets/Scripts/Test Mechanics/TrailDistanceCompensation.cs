using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]
public class TrailDistanceCompensation : MonoBehaviour
{
    [Header("Camera does NOT have to be referenced!")]
    [SerializeField] private Camera cameraOverride;

    [Header("Settings")]
    [SerializeField] private float nearDistance = 5.0f;
    [SerializeField] private float farDistance = 25.0f;
    [SerializeField] private float farWidthMultiplier = 4.0f;

    private ParticleSystem.TrailModule trails;
    private float baseWidth;


    private void Awake()
    {
        trails = GetComponent<ParticleSystem>().trails;
        baseWidth = trails.widthOverTrailMultiplier;
        if (!cameraOverride)
            cameraOverride = Camera.main;
    }

    private void LateUpdate()
    {
        if (!cameraOverride)
            return;
        
        float distance = Vector3.Distance(cameraOverride.transform.position, transform.position);
        float t = Mathf.InverseLerp(nearDistance, farDistance, distance);
        t = t * t * (3.0f - 2.0f * t);
        trails.widthOverTrailMultiplier = baseWidth * Mathf.Lerp(1.0f, farWidthMultiplier, t);
    }
}
