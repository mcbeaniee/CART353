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
    public bool autoCollectChildSocketsWhenEmpty = true;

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
            Debug.LogWarning("Assign a Starting Piece Prefab on SocketDungeonGenerator.", this);
            return;
        }

        Physics.SyncTransforms();

        ModularPiece start = Instantiate(startingPiecePrefab, transform.position, transform.rotation, transform);
        if (start == null)
        {
            Debug.LogWarning("Failed to instantiate Starting Piece Prefab.", this);
            return;
        }

        _spawnedPieces.Add(start);
        Physics.SyncTransforms();
        EnqueueSockets(start);

        int safetyCounter = 0;
        int maxIterations = Mathf.Max(maxPieces * Mathf.Max(1, maxAttemptsPerSocket) * 4, 100);

        while (_openSockets.Count > 0 && _spawnedPieces.Count < maxPieces && safetyCounter < maxIterations)
        {
            safetyCounter++;

            RoomSocket socket = _openSockets.Dequeue();
            if (socket == null || socket.gameObject == null || socket.isConnected)
            {
                continue;
            }

            TryAttachPiece(socket);
        }
    }

    private bool TryAttachPiece(RoomSocket targetSocket)
    {
        if (targetSocket == null || targetSocket.gameObject == null || targetSocket.isConnected)
        {
            return false;
        }

        List<ModularPiece> pool = PickCandidatePool();
        if (pool == null || pool.Count == 0)
        {
            return false;
        }

        for (int attempt = 0; attempt < maxAttemptsPerSocket; attempt++)
        {
            ModularPiece prefab = pool[Random.Range(0, pool.Count)];
            if (prefab == null || prefab.gameObject == null)
            {
                continue;
            }

            if (prefab.entrySocketType != targetSocket.socketType)
            {
                continue;
            }

            ModularPiece candidate = Instantiate(prefab, transform);
            if (candidate == null)
            {
                continue;
            }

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
        bool hasHallways = HasAnyValidPrefab(hallwayPrefabs);
        bool hasRooms = HasAnyValidPrefab(roomPrefabs);

        if (hasHallways && hasRooms)
        {
            return Random.value < hallwayChance ? hallwayPrefabs : roomPrefabs;
        }

        if (hasHallways)
        {
            return hallwayPrefabs;
        }

        if (hasRooms)
        {
            return roomPrefabs;
        }

        return null;
    }

    private bool HasAnyValidPrefab(List<ModularPiece> list)
    {
        if (list == null || list.Count == 0)
        {
            return false;
        }

        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] != null && list[i].gameObject != null)
            {
                return true;
            }
        }

        return false;
    }

    private void AlignPieceToSocket(ModularPiece piece, RoomSocket targetSocket)
    {
    if (piece == null || targetSocket == null)
    {
        return;
    }

    Transform entry = ResolveEntryTransform(piece);
    Transform targetTransform = targetSocket.transform;

    // Align the piece's forward/inward axis with the target exit socket's outward forward direction
    Vector3 desiredForward = targetTransform.forward;
    if (desiredForward.sqrMagnitude < 0.0001f)
    {
        desiredForward = Vector3.forward;
    }

    Quaternion targetEntryRotation = Quaternion.LookRotation(desiredForward, Vector3.up);
    Quaternion rotationDelta = targetEntryRotation * Quaternion.Inverse(entry.rotation);
    piece.transform.rotation = rotationDelta * piece.transform.rotation;

    Physics.SyncTransforms();

        float seamOverlap = 0.005f; // 5mm overlap to prevent hairline light leaks
        Vector3 positionDelta = (targetTransform.position - entry.position) + (desiredForward.normalized * seamOverlap);
        piece.transform.position += positionDelta;
    }

    private Transform ResolveEntryTransform(ModularPiece piece)
    {
        if (piece.entryPoint != null)
        {
            return piece.entryPoint;
        }

        RoomSocket[] sockets = piece.GetComponentsInChildren<RoomSocket>(true);
        for (int i = 0; i < sockets.Length; i++)
        {
            RoomSocket socket = sockets[i];
            if (socket != null && socket.gameObject != null &&
                socket.gameObject.name.ToLowerInvariant().Contains("entry"))
            {
                return socket.transform;
            }
        }

        return piece.transform;
    }

    private bool OverlapsExisting(ModularPiece candidate)
    {
        if (candidate == null)
        {
            return true;
        }

        Vector3 center = candidate.GetWorldCenter();
        Vector3 halfExtents = candidate.GetWorldHalfExtents() * 0.92f;

        Collider[] hits = Physics.OverlapBox(
            center,
            halfExtents,
            candidate.transform.rotation,
            geometryLayerMask,
            QueryTriggerInteraction.Ignore
        );

        for (int i = 0; i < hits.Length; i++)
        {
            Collider hit = hits[i];
            if (hit == null)
            {
                continue;
            }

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
        if (piece == null)
        {
            return;
        }

        bool queuedAny = false;

        if (piece.exitSockets != null)
        {
            for (int i = 0; i < piece.exitSockets.Count; i++)
            {
                RoomSocket socket = piece.exitSockets[i];
                if (socket != null && socket.gameObject != null && !socket.isConnected)
                {
                    _openSockets.Enqueue(socket);
                    queuedAny = true;
                }
            }
        }

        if (!queuedAny && autoCollectChildSocketsWhenEmpty)
        {
            RoomSocket[] childSockets = piece.GetComponentsInChildren<RoomSocket>(true);
            for (int i = 0; i < childSockets.Length; i++)
            {
                RoomSocket socket = childSockets[i];
                if (socket != null && socket.gameObject != null && !socket.isConnected)
                {
                    if (piece.entryPoint != null && socket.transform == piece.entryPoint)
                    {
                        continue;
                    }

                    _openSockets.Enqueue(socket);
                }
            }
        }
    }

    [ContextMenu("Clear Dungeon")]
    public void ClearDungeon()
    {
        _openSockets.Clear();

        for (int i = 0; i < _spawnedPieces.Count; i++)
        {
            ModularPiece piece = _spawnedPieces[i];
            if (piece != null && piece.gameObject != null)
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