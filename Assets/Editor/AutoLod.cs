using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Gives models a cheap far-away version (an LOD) on their own.
//
// - Anything placed in a scene (dragged in, duplicated, built by the Floor Plan Builder) whose mesh is in
//   AutoLodRules gets an LODGroup: the detailed mesh up close, the rule's low model further away.
// - The low model goes in a child named "<low model> (LOD1)", at the same height (or centre) as the detailed one.
// - Objects that already have an LODGroup are left alone, so removing one by hand keeps it removed.
// - Tools > LOD > Add LODs In Open Scenes does the same for everything already in the scene.
// - Tools > LOD > Edit Rules shows the list of models and their low versions (made with defaults if missing).
// - Tools > LOD > Auto LOD For New Objects turns the automatic part on or off (per computer).
[InitializeOnLoad]
public static class AutoLod
{
    const string RulesPath = "Assets/Editor/AutoLodRules.asset";
    const string EnabledKey = "AutoLod.Enabled";
    const string MenuToggle = "Tools/LOD/Auto LOD For New Objects";

    static AutoLod()
    {
        ObjectChangeEvents.changesPublished += OnChangesPublished;
    }

    static bool Enabled
    {
        get => EditorPrefs.GetBool(EnabledKey, true);
        set => EditorPrefs.SetBool(EnabledKey, value);
    }

    [MenuItem(MenuToggle)]
    static void ToggleEnabled() => Enabled = !Enabled;

    [MenuItem(MenuToggle, true)]
    static bool ToggleEnabledValidate()
    {
        Menu.SetChecked(MenuToggle, Enabled);
        return true;
    }

    [MenuItem("Tools/LOD/Add LODs In Open Scenes")]
    static void AddToOpenScenes()
    {
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Add LODs In Open Scenes");
        int group = Undo.GetCurrentGroup();

        int added = 0;
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (!scene.isLoaded)
                continue;
            foreach (GameObject root in scene.GetRootGameObjects())
                added += Apply(root);
        }

        Undo.CollapseUndoOperations(group);
        Debug.Log($"Auto LOD: added an LOD to {added} objects.");
    }

    [MenuItem("Tools/LOD/Edit Rules")]
    static void EditRules()
    {
        Selection.activeObject = LoadOrCreateRules();
    }

    // ---- applying the rules ----

    // Adds the far version to everything under root that matches a rule and has no LODGroup yet.
    // Returns how many objects got one.
    public static int Apply(GameObject root)
    {
        AutoLodRules rules = LoadOrCreateRules();
        if (rules == null || rules.rules == null)
            return 0;

        int added = 0;
        foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
        {
            if (filter.sharedMesh == null || filter.GetComponentInParent<LODGroup>(true) != null)
                continue;

            AutoLodRules.Rule rule = FindRule(rules, filter.sharedMesh);
            if (rule != null && AddLod(filter, rule))
                added++;
        }
        return added;
    }

    static AutoLodRules.Rule FindRule(AutoLodRules rules, Mesh mesh)
    {
        foreach (AutoLodRules.Rule rule in rules.rules)
            if (rule != null && rule.lowModel != null && rule.nearMeshes != null)
                foreach (Mesh near in rule.nearMeshes)
                    if (near == mesh)
                        return rule;
        return null;
    }

    static bool AddLod(MeshFilter filter, AutoLodRules.Rule rule)
    {
        MeshRenderer renderer = filter.GetComponent<MeshRenderer>();
        MeshFilter lowFilter = rule.lowModel.GetComponentInChildren<MeshFilter>();
        MeshRenderer lowSource = lowFilter != null ? lowFilter.GetComponent<MeshRenderer>() : null;
        if (renderer == null || lowFilter == null || lowFilter.sharedMesh == null || lowSource == null)
            return false;

        // put the low version where the detailed one is: same top for floors, same centre otherwise
        Bounds near = filter.sharedMesh.bounds;
        Bounds far = lowFilter.sharedMesh.bounds;
        Vector3 offset = near.center - far.center;
        if (rule.align == AutoLodRules.Align.Top)
            offset.y = near.max.y - far.max.y;

        var low = new GameObject(rule.lowModel.name + " (LOD1)");
        Undo.RegisterCreatedObjectUndo(low, "Add LOD");
        low.layer = filter.gameObject.layer;
        low.transform.SetParent(filter.transform, false);
        low.transform.localPosition = offset;
        low.AddComponent<MeshFilter>().sharedMesh = lowFilter.sharedMesh;
        MeshRenderer lowRenderer = low.AddComponent<MeshRenderer>();
        lowRenderer.sharedMaterials = lowSource.sharedMaterials;
        lowRenderer.shadowCastingMode = renderer.shadowCastingMode;
        lowRenderer.receiveShadows = renderer.receiveShadows;
        GameObjectUtility.SetStaticEditorFlags(low, GameObjectUtility.GetStaticEditorFlags(filter.gameObject));

        // detailed mesh up close; the low one from switchAt down, and never hidden
        LODGroup lodGroup = Undo.AddComponent<LODGroup>(filter.gameObject);
        lodGroup.SetLODs(new[]
        {
            new LOD(rule.switchAt, new Renderer[] { renderer }),
            new LOD(0f, new Renderer[] { lowRenderer }),
        });
        lodGroup.RecalculateBounds();
        return true;
    }

    // ---- the rules asset ----

    static AutoLodRules LoadOrCreateRules()
    {
        var rules = AssetDatabase.LoadAssetAtPath<AutoLodRules>(RulesPath);
        if (rules != null)
            return rules;

        // first use: start with the stone floor and its baked low version
        rules = ScriptableObject.CreateInstance<AutoLodRules>();
        var nearMeshes = new List<Mesh>();
        foreach (string path in new[] { "Assets/Project/Art/Models/Floors/Floor_Stone_1.fbx", "Assets/Project/Art/Models/Floors/Floor_Stone_1_High.fbx" })
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null)
                nearMeshes.Add(mesh);
        }
        rules.rules = new[]
        {
            new AutoLodRules.Rule
            {
                name = "Stone floor 4x4",
                nearMeshes = nearMeshes.ToArray(),
                lowModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Project/Art/Models/Floors/Floor_Low.fbx"),
                switchAt = 0.2f,
                align = AutoLodRules.Align.Top,
            },
        };
        AssetDatabase.CreateAsset(rules, RulesPath);
        AssetDatabase.SaveAssets();
        return rules;
    }

    // ---- automatic part ----

    // InstanceIDToObject is marked obsolete in Unity 6.3, but the change events only give an instance id
#pragma warning disable CS0618
    static void OnChangesPublished(ref ObjectChangeEventStream stream)
    {
        if (!Enabled || EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        for (int i = 0; i < stream.length; i++)
        {
            if (stream.GetEventType(i) != ObjectChangeKind.CreateGameObjectHierarchy)
                continue;

            stream.GetCreateGameObjectHierarchyEvent(i, out var created);
            var go = EditorUtility.InstanceIDToObject(created.instanceId) as GameObject;
            if (InScene(go))
                Apply(go);
        }
    }
#pragma warning restore CS0618

    static bool InScene(GameObject go)
    {
        // only scene objects: in prefab mode this would change the prefab for every scene
        return go != null && go.scene.IsValid() && !EditorUtility.IsPersistent(go)
            && PrefabStageUtility.GetPrefabStage(go) == null;
    }
}
