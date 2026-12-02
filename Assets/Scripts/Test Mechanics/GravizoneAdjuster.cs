using UnityEngine;

[ExecuteAlways]
public class GravizoneAdjuster : MonoBehaviour
{
    [SerializeField] private Transform top;
    [SerializeField] private Transform bottom;

    [SerializeField, Min(0.0f)] private float distance = 2.0f;
    [SerializeField, HideInInspector] private float initialOffset;

    private BoxCollider flightVolume;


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
    }

    public void SetTopPosition(Vector3 localPosition)
    {
        if (top == null || bottom == null)
            return;
        distance = Mathf.Max(0.0f, localPosition.y);
        localPosition.y = distance;
        top.localPosition = localPosition;
        ApplyFlightVolume();
    }


    private void ApplyFlightVolume()
    {
        if (flightVolume == null)
            flightVolume = GetComponent<BoxCollider>();
        if (flightVolume == null)
        {
            Debug.LogWarning("GravizoneAdjuster did not find a BoxCollider", this);
            return;
        }
        
        flightVolume.isTrigger = true;

        Vector3 center = flightVolume.center;
        center.y = distance = 0.5f;
        flightVolume.center = center;

        Vector3 size = flightVolume.size;
        size.y = distance;
        flightVolume.size = size;
    }
}
