using System.Collections.Generic;
using UnityEngine;


public class ModularPiece : MonoBehaviour
{
    private void OnDrawGizmosSelected()
    {
    Gizmos.color = Color.yellow;
    Gizmos.matrix = transform.localToWorldMatrix;
    Gizmos.DrawWireCube(localBounds.center, localBounds.size);
    }
    public SocketType entrySocketType = SocketType.Doorway;
    public Transform entryPoint;
    public List<RoomSocket> exitSockets = new List<RoomSocket>();
    public Bounds localBounds = new Bounds(new Vector3(0f, 1.5f, 2f), new Vector3(4f, 3f, 4f));

    public Vector3 GetWorldCenter()
    {
        return transform.TransformPoint(localBounds.center);
    }

    public Vector3 GetWorldHalfExtents()
    {
        Vector3 scaledSize = Vector3.Scale(localBounds.size, transform.lossyScale);
        return scaledSize * 0.5f;
    }
}

