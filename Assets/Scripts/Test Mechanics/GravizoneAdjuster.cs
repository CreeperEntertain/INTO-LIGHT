using UnityEngine;

[ExecuteAlways]
public class GravizoneAdjuster : MonoBehaviour
{
    [SerializeField] private Transform top;
    [SerializeField] private Transform bottom;

    [SerializeField, Min(0.0f)] private float distance = 2.0f;
    [SerializeField, HideInInspector] private float initialOffset;

    private BoxCollider flightVolume;
    private ParticleSystem particleVolume;


    public Transform Top => top;
    public Transform Bottom => bottom;

    public float Distance
    {
        get => distance;
        set
        {
            distance = Mathf.Max(0.0f, value);
            ApplyDistance();
        }
    }


    private void OnEnable()
        => ApplyDistance();

    private void OnValidate()
    {
        distance = Mathf.Max(0.0f, distance);
        ApplyDistance();
    }


    public void ApplyDistance()
    {
        if (top == null || bottom == null)
            return;
        Vector3 position = top.localPosition;
        position.y = distance;
        top.localPosition = position;
        ApplyFlightVolume();
        ApplyParticleVolume();
    }

    public void SetTopPosition(Vector3 localPosition)
    {
        if (top == null || bottom == null)
            return;
        distance = Mathf.Max(0.0f, localPosition.y);
        localPosition.y = distance;
        top.localPosition = localPosition;
        ApplyFlightVolume();
        ApplyParticleVolume();
    }


    private void ApplyFlightVolume()
    {
        if (flightVolume == null)
            flightVolume = GetComponent<BoxCollider>();
        if (flightVolume == null)
            return;
        
        flightVolume.isTrigger = true;

        Vector3 center = flightVolume.center;
        center.y = distance * 0.5f;
        flightVolume.center = center;

        Vector3 size = flightVolume.size;
        size.y = distance;
        flightVolume.size = size;
    }

    private void ApplyParticleVolume()
    {
        if (particleVolume == null)
            particleVolume = GetComponent<ParticleSystem>();
        if (particleVolume == null)
            return;
        
        var shape = particleVolume.shape;
        const float volumeShortening = 0.2f;

        Vector3 position = shape.position;
        position.y = Mathf.Max(0.0f, (distance - volumeShortening) * 0.5f);
        shape.position = position;

        Vector3 scale = shape.scale;
        scale.z = Mathf.Max(0.0f, distance - volumeShortening);
        shape.scale = scale;

        var emission = particleVolume.emission;
        const int rate = 10;

        float volume = shape.scale.x * shape.scale.y * shape.scale.z;
        emission.rateOverTime = volume * rate;
    }
}
