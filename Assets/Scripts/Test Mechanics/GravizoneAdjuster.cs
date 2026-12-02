using UnityEngine;

[ExecuteAlways]
public class GravizoneAdjuster : MonoBehaviour
{
    [SerializeField] private Transform top;
    [SerializeField] private Transform bottom;

    [SerializeField, Min(0.0f)] private float distance = 2.0f;
    [SerializeField, HideInInspector] private float initialOffset;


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
    {
        if (top != null && bottom != null)
            initialOffset = top.localPosition.y - bottom.localPosition.y;
        ApplyDistance();
    }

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
        position.y = bottom.localPosition.y + initialOffset + distance;
        top.localPosition = position;
    }

    public void SetTopPosition(Vector3 localPosition)
    {
        if (top == null || bottom == null)
            return;
        top.localPosition = localPosition;
        distance = Mathf.Max(0.0f, localPosition.y - bottom.localPosition.y - initialOffset);
    }
}
