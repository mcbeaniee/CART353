#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class BlendToModularPrefabTool
{
    private const string DefaultOutputFolder = "Assets/Prefabs/GeneratedModular";

    private static readonly string[] ExitPrefixes =
    {
        "Socket_Exit",
        "ExitSocket",
        "Socket_Door",
        "DoorSocket",
        "Socket_Hall",
        "HallSocket"
    };

    private static readonly string[] EntryPrefixes =
    {
        "Socket_Entry",
        "EntrySocket"
    };

    [MenuItem("Tools/Dungeon/Create Modular Prefabs From Selection", true)]
    private static bool ValidateCreateModularPrefabs()
    {
        return Selection.objects != null && Selection.objects.Length > 0;
    }

    [MenuItem("Tools/Dungeon/Create Modular Prefabs From Selection")]
    private static void CreateModularPrefabs()
    {
        EnsureFolderExists(DefaultOutputFolder);

        int createdCount = 0;

        foreach (Object selected in Selection.objects)
        {
            if (selected == null) continue;

            Mesh sourceMesh = selected as Mesh;
            GameObject sourceGo = selected as GameObject;

            if (sourceMesh == null && sourceGo != null)
            {
                MeshFilter mf = sourceGo.GetComponentInChildren<MeshFilter>();
                if (mf != null)
                {
                    sourceMesh = mf.sharedMesh;
                }
            }

            if (sourceMesh == null)
            {
                Debug.LogWarning($"Skipping '{selected.name}': no Mesh found.");
                continue;
            }

            Material[] sourceMaterials = GetMaterialsForSelection(selected, sourceGo);
            string safeName = SanitizeFileName(sourceMesh.name);
            string prefabPath = AssetDatabase.GenerateUniqueAssetPath($"{DefaultOutputFolder}/Prefab_{safeName}.prefab");

            GameObject root = new GameObject($"Prefab_{safeName}");
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            GameObject meshChild = new GameObject(safeName);
            meshChild.transform.SetParent(root.transform, false);

            MeshFilter childFilter = meshChild.AddComponent<MeshFilter>();
            childFilter.sharedMesh = sourceMesh;

            MeshRenderer childRenderer = meshChild.AddComponent<MeshRenderer>();
            if (sourceMaterials != null && sourceMaterials.Length > 0)
            {
                childRenderer.sharedMaterials = sourceMaterials;
            }

            ModularPiece modularPiece = root.AddComponent<ModularPiece>();
            modularPiece.localBounds = sourceMesh.bounds;
            modularPiece.exitSockets = new List<RoomSocket>();

            if (sourceGo != null)
            {
                CreateSocketsFromMarkers(sourceGo.transform, root.transform, modularPiece);
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);

            createdCount++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"Created {createdCount} modular prefab(s) in '{DefaultOutputFolder}'.");
    }

    private static void CreateSocketsFromMarkers(Transform sourceRoot, Transform prefabRoot, ModularPiece piece)
    {
        Transform[] allChildren = sourceRoot.GetComponentsInChildren<Transform>(true);

        foreach (Transform marker in allChildren)
        {
            if (marker == sourceRoot) continue;

            if (StartsWithAny(marker.name, EntryPrefixes, out _))
            {
                GameObject entryObj = new GameObject(SanitizeFileName(marker.name));
                entryObj.transform.SetParent(prefabRoot, false);
                CopyRelativeTransform(marker, sourceRoot, entryObj.transform);

                piece.entryPoint = entryObj.transform;
                piece.entrySocketType = InferSocketType(marker.name);
            }
            else if (StartsWithAny(marker.name, ExitPrefixes, out _))
            {
                GameObject socketObj = new GameObject(SanitizeFileName(marker.name));
                socketObj.transform.SetParent(prefabRoot, false);
                CopyRelativeTransform(marker, sourceRoot, socketObj.transform);

                RoomSocket socket = socketObj.AddComponent<RoomSocket>();
                socket.socketType = InferSocketType(marker.name);
                piece.exitSockets.Add(socket);
            }
        }
    }

    private static void CopyRelativeTransform(Transform sourceMarker, Transform sourceRoot, Transform target)
    {
        // Convert marker pose into sourceRoot's local space so scale/rotation offsets on the imported mesh apply cleanly
        Matrix4x4 relativeMatrix = sourceRoot.worldToLocalMatrix * sourceMarker.localToWorldMatrix;
        target.localPosition = relativeMatrix.GetColumn(3);
        target.localRotation = relativeMatrix.rotation;
    }

    private static SocketType InferSocketType(string markerName)
    {
        string lower = markerName.ToLowerInvariant();
        if (lower.Contains("hall") || lower.Contains("corridor") || lower.Contains("end"))
        {
            return SocketType.HallwayEnd;
        }
        return SocketType.Doorway;
    }

    private static bool StartsWithAny(string value, string[] prefixes, out string matchedPrefix)
    {
        foreach (string prefix in prefixes)
        {
            if (value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                matchedPrefix = prefix;
                return true;
            }
        }

        matchedPrefix = null;
        return false;
    }

    private static Material[] GetMaterialsForSelection(Object selected, GameObject sourceGo)
    {
        if (sourceGo != null)
        {
            MeshRenderer renderer = sourceGo.GetComponentInChildren<MeshRenderer>();
            if (renderer != null && renderer.sharedMaterials.Length > 0)
            {
                return renderer.sharedMaterials;
            }
        }

        string assetPath = AssetDatabase.GetAssetPath(selected);
        if (!string.IsNullOrEmpty(assetPath))
        {
            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            foreach (Object sub in subAssets)
            {
                if (sub is Material mat && mat.name == selected.name)
                {
                    return new[] { mat };
                }
            }
        }

        return new Material[] { AssetDatabase.GetBuiltinExtraResource<Material>("Default-Material.mat") };
    }

    private static void EnsureFolderExists(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath)) return;

        string[] parts = folderPath.Split('/');
        string current = parts[0];

        for (int i = 1; i < parts.Length; i++)
        {
            string next = $"{current}/{parts[i]}";
            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, parts[i]);
            }
            current = next;
        }
    }

    private static string SanitizeFileName(string rawName)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
        {
            rawName = rawName.Replace(c, '_');
        }
        return rawName;
    }
}
#endif
