using System.Collections.Generic;
using UnityEngine;

public class SocketDungeonGenerator : MonoBehaviour
{
    [Header("Prefabs & Physics")]
    public ModularPiece startingPiecePrefab;
    public List<ModularPiece> roomPrefabs = new List<ModularPiece>();
    public List<ModularPiece> hallwayPrefabs = new List<ModularPiece>();
    public LayerMask geometryLayerMask;

    [Header("Generation Settings")]
    public int maxPieces = 25;
    public int maxAttemptsPerSocket = 12;
    [Range(0f, 1f)] public float hallwayChance = 0.6f;
    public bool generateOnStart = true;

    private readonly Queue<RoomSocket> _openSockets = new Queue<RoomSocket>();
    private readonly List<ModularPiece> _spawnedPieces = new List<ModularPiece>();

    private void Start()
    {
        if (generateOnStart)
        {
            Generate();
        }
    }

    [ContextMenu("Generate Dungeon")]
    public void Generate()
    {
        ClearDungeon();

        if (startingPiecePrefab == null)
        {
            Debug.LogWarning("Assign a Starting Piece Prefab on SocketDungeonGenerator.");
            return;
        }

        Physics.SyncTransforms();

        ModularPiece start = Instantiate(startingPiecePrefab, transform.position, transform.rotation, transform);
        _spawnedPieces.Add(start);
        Physics.SyncTransforms();
        EnqueueSockets(start);

        while (_openSockets.Count > 0 && _spawnedPieces.Count < maxPieces)
        {
            RoomSocket socket = _openSockets.Dequeue();
            if (socket == null || socket.isConnected) continue;

            TryAttachPiece(socket);
        }
    }

    private bool TryAttachPiece(RoomSocket targetSocket)
    {
        List<ModularPiece> pool = PickCandidatePool();
        if (pool == null || pool.Count == 0) return false;

        for (int attempt = 0; attempt < maxAttemptsPerSocket; attempt++)
        {
            ModularPiece prefab = pool[Random.Range(0, pool.Count)];
            if (prefab == null || prefab.entrySocketType != targetSocket.socketType) continue;

            ModularPiece candidate = Instantiate(prefab, transform);
            AlignPieceToSocket(candidate, targetSocket);
            Physics.SyncTransforms();

            if (!OverlapsExisting(candidate))
            {
                targetSocket.isConnected = true;
                _spawnedPieces.Add(candidate);
                EnqueueSockets(candidate);
                return true;
            }

            Destroy(candidate.gameObject);
        }

        return false;
    }

    private List<ModularPiece> PickCandidatePool()
    {
        bool hasHallways = hallwayPrefabs != null && hallwayPrefabs.Count > 0;
        bool hasRooms = roomPrefabs != null && roomPrefabs.Count > 0;

        if (hasHallways && hasRooms)
        {
            return Random.value < hallwayChance ? hallwayPrefabs : roomPrefabs;
        }

        return hasHallways ? hallwayPrefabs : roomPrefabs;
    }

    private void AlignPieceToSocket(ModularPiece piece, RoomSocket targetSocket)
    {
        Transform entry = piece.entryPoint != null ? piece.entryPoint : piece.transform;

        Vector3 desiredForward = -targetSocket.transform.forward;
        Quaternion targetEntryRotation = Quaternion.LookRotation(desiredForward, Vector3.up);

        Quaternion rotationDelta = targetEntryRotation * Quaternion.Inverse(entry.rotation);
        piece.transform.rotation = rotationDelta * piece.transform.rotation;

        Vector3 positionDelta = targetSocket.transform.position - entry.position;
        piece.transform.position += positionDelta;
    }

    private bool OverlapsExisting(ModularPiece candidate)
    {
        Vector3 center = candidate.GetWorldCenter();
        Vector3 halfExtents = candidate.GetWorldHalfExtents() * 0.92f;

        Collider[] hits = Physics.OverlapBox(
            center,
            halfExtents,
            candidate.transform.rotation,
            geometryLayerMask,
            QueryTriggerInteraction.Ignore
        );

        foreach (Collider hit in hits)
        {
            ModularPiece hitPiece = hit.GetComponentInParent<ModularPiece>();
            if (hitPiece != null && hitPiece != candidate)
            {
                return true;
            }
        }

        return false;
    }

    private void EnqueueSockets(ModularPiece piece)
    {
        foreach (RoomSocket socket in piece.exitSockets)
        {
            if (socket != null && !socket.isConnected)
            {
                _openSockets.Enqueue(socket);
            }
        }
    }

    [ContextMenu("Clear Dungeon")]
    public void ClearDungeon()
    {
        _openSockets.Clear();
        foreach (ModularPiece piece in _spawnedPieces)
        {
            if (piece != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(piece.gameObject);
                }
                else
                {
                    DestroyImmediate(piece.gameObject);
                }
            }
        }
        _spawnedPieces.Clear();
    }
}