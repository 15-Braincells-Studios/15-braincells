using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Saves the props placed under the room headers (Entrance hall, Kitchen, ...) as one prefab per room,
/// so they can be put back after someone changes the map.
///
/// Tools > Room Props > Save Room Props As Prefabs
///   For every room header in the open scene, copies its props into
///   Assets/Project/Prefabs/RoomProps/Props - &lt;room&gt;.prefab.
///   When the header sits inside a map prefab instance (FINAL MAP), only the objects that were
///   added in the scene are taken, not the walls and floors of the map prefab itself.
///   The scene objects are left as they are; the props keep their links to their own prefabs.
///
/// Tools > Room Props > Place Room Props In Scene
///   Places every saved room prefab back in the open scene at the same world position it was saved at,
///   under the matching room header when that header exists.
/// </summary>
public static class RoomPropsPrefabTool
{
    const string OutputFolder = "Assets/Project/Prefabs/RoomProps";
    const string PrefabPrefix = "Props - ";

    // Header names as they appear in the hierarchy (matched case-insensitively).
    // Each entry: the name used for the prefab file, then every spelling the header may have.
    static readonly string[][] Rooms =
    {
        new[] { "Entrance hall" },
        new[] { "Kitchen" },
        new[] { "Kitchen storage" },
        new[] { "Kitchen pantry" },
        new[] { "Dining hall" },
        new[] { "Infirmary", "Infermary" },
        new[] { "Alchemy room" },
        new[] { "Throne room" },
    };

    [MenuItem("Tools/Room Props/Save Room Props As Prefabs")]
    static void SaveRoomProps()
    {
        var scene = EditorSceneManager.GetActiveScene();
        EnsureFolder(OutputFolder);

        var report = new List<string>();
        var previousSelection = Selection.objects;

        try
        {
            foreach (var room in Rooms)
            {
                string roomName = room[0];
                EditorUtility.DisplayProgressBar("Room Props", $"Saving {roomName}...", 0f);

                var header = FindHeader(scene, room);
                if (header == null)
                {
                    report.Add($"{roomName}: header not found in the scene, skipped");
                    continue;
                }

                var props = GetProps(header);
                if (props.Count == 0)
                {
                    report.Add($"{roomName}: no props found, skipped");
                    continue;
                }

                string path = $"{OutputFolder}/{PrefabPrefix}{roomName}.prefab";
                SaveAsPrefab(header, props, roomName, path);
                report.Add($"{roomName}: {props.Count} props → {path}");
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            Selection.objects = previousSelection;
        }

        AssetDatabase.SaveAssets();
        string text = string.Join("\n", report);
        Debug.Log("[Room Props] Saved:\n" + text);
        EditorUtility.DisplayDialog("Room Props saved", text, "OK");
    }

    [MenuItem("Tools/Room Props/Place Room Props In Scene")]
    static void PlaceRoomProps()
    {
        var scene = EditorSceneManager.GetActiveScene();
        var guids = AssetDatabase.FindAssets("t:Prefab", new[] { OutputFolder });
        if (guids.Length == 0)
        {
            EditorUtility.DisplayDialog("Room Props", $"No saved room prefabs found in {OutputFolder}.", "OK");
            return;
        }

        if (!EditorUtility.DisplayDialog("Place Room Props",
                $"This places {guids.Length} room prop prefab(s) in '{scene.name}'.\n\n" +
                "Remove the old props first if they are still in the scene, otherwise they will be doubled.",
                "Place", "Cancel"))
            return;

        Undo.SetCurrentGroupName("Place Room Props");
        int group = Undo.GetCurrentGroup();
        var report = new List<string>();

        foreach (var guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            string roomName = Path.GetFileNameWithoutExtension(path).Replace(PrefabPrefix, "");

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            Undo.RegisterCreatedObjectUndo(instance, "Place Room Props");

            // The prefab root holds the world pose of the header it was saved from.
            var room = Rooms.FirstOrDefault(r => r.Any(n => Same(n, roomName))) ?? new[] { roomName };
            var header = FindHeader(scene, room);
            if (header != null)
            {
                Undo.SetTransformParent(instance.transform, header, true, "Place Room Props");
                report.Add($"{roomName}: placed under '{header.name}'");
            }
            else
            {
                report.Add($"{roomName}: header not found, placed at the scene root");
            }
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        string text = string.Join("\n", report);
        Debug.Log("[Room Props] Placed:\n" + text);
        EditorUtility.DisplayDialog("Room Props placed", text, "OK");
    }

    // ---------------------------------------------------------------------------------------------

    static void SaveAsPrefab(Transform header, List<GameObject> props, string roomName, string path)
    {
        // Temporary root at the header's world pose, so the props keep their place relative to the room.
        var root = new GameObject(PrefabPrefix + roomName);
        root.transform.SetPositionAndRotation(header.position, header.rotation);
        root.transform.localScale = header.lossyScale;

        try
        {
            // Duplicating through the editor keeps the links to the props' own prefabs
            // (Object.Instantiate would turn them into plain objects).
            Selection.objects = props.Cast<Object>().ToArray();
            Unsupported.DuplicateGameObjectsUsingPasteboard();
            var copies = Selection.gameObjects;

            // Keep the hierarchy order of the originals, and their names (copies get a number added).
            foreach (var copy in copies.OrderBy(c => c.transform.GetSiblingIndex()))
                copy.transform.SetParent(root.transform, true);

            for (int i = 0; i < props.Count && i < root.transform.childCount; i++)
                root.transform.GetChild(i).name = props[i].name;

            PrefabUtility.SaveAsPrefabAsset(root, path, out bool success);
            if (!success)
                Debug.LogError($"[Room Props] Could not save {path}");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    static List<GameObject> GetProps(Transform header)
    {
        bool insidePrefabInstance = PrefabUtility.IsPartOfPrefabInstance(header.gameObject);
        var props = new List<GameObject>();
        foreach (Transform child in header)
        {
            if (!insidePrefabInstance || PrefabUtility.IsAddedGameObjectOverride(child.gameObject))
                props.Add(child.gameObject);
        }
        return props;
    }

    static Transform FindHeader(UnityEngine.SceneManagement.Scene scene, string[] names)
    {
        var matches = new List<Transform>();
        foreach (var rootObject in scene.GetRootGameObjects())
            foreach (var t in rootObject.GetComponentsInChildren<Transform>(true))
                if (names.Any(n => Same(t.name, n)))
                    matches.Add(t);

        if (matches.Count == 0)
            return null;

        // If several objects share the name, take the one with the most props.
        return matches.OrderByDescending(m => GetProps(m).Count).First();
    }

    static bool Same(string a, string b) =>
        string.Equals(a.Trim(), b.Trim(), System.StringComparison.OrdinalIgnoreCase);

    static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder))
            return;
        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }
}
