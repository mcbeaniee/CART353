#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class SocketAlignmentUtility
{
    [MenuItem("Tools/Dungeon/Snap Sockets To LocalBounds Faces (0.01m)")]
    public static void SnapSocketsToBounds()
    {
        GameObject[] selected = Selection.gameObjects;
        if (selected == null || selected.Length == 0)
        {
            Debug.LogWarning("Select one or more ModularPiece prefabs or scene objects first.");
            return;
        }

        const float snapStep = 0.01f;
        int modifiedCount = 0;

        foreach (GameObject go in selected)
        {
            ModularPiece piece = go.GetComponentInChildren<ModularPiece>(true);
            if (piece == null) continue;

            Undo.RecordObject(piece.gameObject, "Snap Dungeon Sockets");

            Bounds b = piece.localBounds;
            Vector3 min = b.min;
            Vector3 max = b.max;

            if (piece.entryPoint != null)
            {
                Undo.RecordObject(piece.entryPoint, "Snap Entry Socket");
                Vector3 localPos = piece.transform.InverseTransformPoint(piece.entryPoint.position);
                localPos = SnapToNearestFace(localPos, min, max, snapStep);
                piece.entryPoint.position = piece.transform.TransformPoint(localPos);
            }

            if (piece.exitSockets != null)
            {
                foreach (RoomSocket socket in piece.exitSockets)
                {
                    if (socket == null) continue;
                    Undo.RecordObject(socket.transform, "Snap Exit Socket");
                    Vector3 localPos = piece.transform.InverseTransformPoint(socket.transform.position);
                    localPos = SnapToNearestFace(localPos, min, max, snapStep);
                    socket.transform.position = piece.transform.TransformPoint(localPos);
                }
            }

            EditorUtility.SetDirty(piece);
            modifiedCount++;
        }

        Debug.Log($"Snapped sockets on {modifiedCount} piece(s).");
    }

    private static Vector3 SnapToNearestFace(Vector3 p, Vector3 min, Vector3 max, float step)
    {
        // Snap X or Z to the nearest bounds face depending on which is closer
        float distMinX = Mathf.Abs(p.x - min.x);
        float distMaxX = Mathf.Abs(p.x - max.x);
        float distMinZ = Mathf.Abs(p.z - min.z);
        float distMaxZ = Mathf.Abs(p.z - max.z);

        float minXDist = Mathf.Min(distMinX, distMaxX);
        float minZDist = Mathf.Min(distMinZ, distMaxZ);

        if (minXDist < minZDist)
        {
            p.x = distMinX < distMaxX ? min.x : max.x;
            p.z = Mathf.Round(p.z / step) * step;
        }
        else
        {
            p.z = distMinZ < distMaxZ ? min.z : max.z;
            p.x = Mathf.Round(p.x / step) * step;
        }

        p.y = Mathf.Round(p.y / step) * step;
        return p;
    }
}
#endif
