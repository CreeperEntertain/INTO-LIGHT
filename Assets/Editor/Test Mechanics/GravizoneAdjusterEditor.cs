using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(GravizoneAdjuster))]
public class GravizoneAdjusterEditor : Editor
{
    private static Vector3 boundsOffset;
    private static Vector3 boundsSize;

    private void OnSceneGUI()
    {
        var adjuster = (GravizoneAdjuster)target;
        if (adjuster.Top == null || adjuster.Bottom == null)
            return;
        
        Transform top = adjuster.Top;

        EditorGUI.BeginChangeCheck();

        Bounds bounds = new Bounds(top.position, Vector3.zero);
        Renderer[] renderers = top.GetComponentsInChildren<Renderer>();
        if (renderers.Length > 0)
        {
            bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
        }

        boundsOffset = bounds.center - top.position;
        boundsSize = bounds.size;

        Vector3 newPosition = Handles.Slider(
            top.position,
            adjuster.transform.up,
            HandleUtility.GetHandleSize(top.position) * 0.1f,
            DrawTopBoundsCap,
            0f
        );
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(top, "Move Gravizone Top");
            Undo.RecordObject(adjuster, "Adjust Gravizone Distance");
            if (!Event.current.shift)
            {
                Vector3 snap = EditorSnapSettings.move;
                if (snap.x > 0f)
                    newPosition.x = Mathf.Round(newPosition.x / snap.x) * snap.x;
                if (snap.y > 0f)
                    newPosition.y = Mathf.Round(newPosition.y / snap.y) * snap.y;
                if (snap.z > 0f)
                    newPosition.z = Mathf.Round(newPosition.z / snap.z) * snap.z;
            }

            top.position = newPosition;
            adjuster.SetTopPosition(top.localPosition);

            EditorUtility.SetDirty(adjuster);
            EditorUtility.SetDirty(top);
        }
    }

    private static void DrawTopBoundsCap(int controlID, Vector3 position, Quaternion rotation, float size, EventType eventType)
    {
        Vector3 boundsCenter = position + boundsOffset;
        if (eventType == EventType.Layout)
        {
            float pickSize = Mathf.Max(boundsSize.x, Mathf.Max(boundsSize.y, boundsSize.z));
            Handles.CubeHandleCap(controlID, boundsCenter, Quaternion.identity, Mathf.Max(pickSize, size * 2f), eventType);
        }
        else if (eventType == EventType.Repaint)
            Handles.DrawWireCube(boundsCenter, boundsSize);
    }
}
