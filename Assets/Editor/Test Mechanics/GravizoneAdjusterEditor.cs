using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(GravizoneAdjuster))]
public class GravizoneAdjusterEditor : Editor
{
    private void OnSceneGUI()
    {
        var adjuster = (GravizoneAdjuster)target;
        if (adjuster.Top == null || adjuster.Bottom == null)
            return;
        
        Transform top = adjuster.Top;

        EditorGUI.BeginChangeCheck();

        Vector3 newPosition = Handles.Slider(
            top.position,
            adjuster.transform.up,
            HandleUtility.GetHandleSize(top.position) * 0.1f,
            Handles.ArrowHandleCap,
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
}
