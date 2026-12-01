using UnityEngine;

public enum SocketType
{
    Doorway,
    HallwayEnd
}

public class RoomSocket : MonoBehaviour
{
    public SocketType socketType = SocketType.Doorway;
    [HideInInspector] public bool isConnected;

    private void OnDrawGizmos()
    {
        Gizmos.color = isConnected ? Color.green : Color.cyan;
        Gizmos.DrawSphere(transform.position, 0.15f);
        Gizmos.DrawRay(transform.position, transform.forward * 1.0f);
    }
}