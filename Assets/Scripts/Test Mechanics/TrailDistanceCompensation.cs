using UnityEngine;

[RequireComponent(typeof(ParticleSystem), typeof(GravizoneAdjuster))]
public class TrailDistanceCompensation : MonoBehaviour
{
    [Header("Camera does NOT have to be referenced!")]
    [SerializeField] private Camera cameraOverride;

    [Header("Settings")]
    [SerializeField] private float nearDistance = 5.0f;
    [SerializeField] private float farDistance = 25.0f;
    [SerializeField] private float farWidthMultiplier = 4.0f;
    [SerializeField, Min(1.0f)] private float referenceResolutionHeight = 1080.0f;

    private ParticleSystem.TrailModule trails;
    private GravizoneAdjuster gravizone;
    private float baseWidth;
    private Color baseTrailColor;


    private void Awake()
    {
        trails = GetComponent<ParticleSystem>().trails;
        gravizone = GetComponent<GravizoneAdjuster>();
        baseWidth = trails.widthOverTrailMultiplier;
        baseTrailColor = trails.colorOverTrail.color;
        if (!cameraOverride)
            cameraOverride = Camera.main;
    }

    private void LateUpdate()
    {
        if (!cameraOverride || !gravizone || !gravizone.Top || !gravizone.Bottom)
            return;
        
        Vector3 bottom = gravizone.Bottom.position;
        Vector3 axis = gravizone.Top.position - bottom;
        float axisLengthSq = axis.sqrMagnitude;
        float pointAlong = axisLengthSq > Mathf.Epsilon
            ? Mathf.Clamp01(Vector3.Dot(cameraOverride.transform.position - bottom, axis) / axisLengthSq) : 0.0f;
        Vector3 nearestPoint = bottom + axis * pointAlong;
        float distance = Vector3.Distance(cameraOverride.transform.position, nearestPoint);

        float t = Mathf.InverseLerp(nearDistance, farDistance, distance);
        t = t * t * (3.0f - 2.0f * t);
        float resolutionScale = referenceResolutionHeight / Mathf.Max(1.0f, cameraOverride.scaledPixelHeight);
        float widthMultiplier = Mathf.Lerp(1.0f, farWidthMultiplier, t) * resolutionScale;

        trails.widthOverTrailMultiplier = baseWidth * widthMultiplier;

        Color trailColor = baseTrailColor;
        trailColor.a *= Mathf.Clamp01(1.0f / widthMultiplier);
        trails.colorOverTrail = new ParticleSystem.MinMaxGradient(trailColor);
    }
}
