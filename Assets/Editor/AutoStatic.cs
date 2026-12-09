using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Makes level geometry fully static: walls, floors and props that never move.
//
// - Anything new placed in a scene (dragged in, duplicated, created) is made static on its own.
// - Adding a moving script (like Door) to a static object later turns static off for it again.
// - Things that move are always left alone: doors, drawers, statue hatches, clues, inspectable
//   and pickup items, NPCs, the player, torches (the flame flickers), lights, particles, UI and
//   cameras. Also everything below them, and everything their scripts point at (a door's hinge).
// - Put a NotStatic component on anything else that moves, so it's left alone too.
// - Tools > Static > Make Open Scenes Static does the same for everything already in the scene.
// - Tools > Static > Auto Static For New Objects turns the automatic part on or off (per computer).
[InitializeOnLoad]
public static class AutoStatic
{
    const string EnabledKey = "AutoStatic.Enabled";
    const string MenuToggle = "Tools/Static/Auto Static For New Objects";

    // Our own scripts that move, rotate, hide or copy their object at runtime
    static readonly HashSet<string> movingScripts = new HashSet<string>
    {
        "NotStatic",
        "Door", "AccuseDoor", "Drawer", "StatueHatch",
        "Inspectable", "Clue", "InventoryItemData", "GeneratedNote", "PresentationCase",
        "CandleHolder", "TorchFlicker",
        "Dialog", "NPCController", "NPC_Wander", "NPC_Set_Wander",
        "PlayerMovement", "ItemInspector", "InspectStage",
        "CinemachineCamera", "CinemachineBrain",
    };

    // Tags our scripts use for things the player picks up or inspects
    static readonly string[] movingTags = { "pickup", "inspect" };

    static AutoStatic()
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

    [MenuItem("Tools/Static/Make Open Scenes Static")]
    static void MakeOpenScenesStatic()
    {
        // one Ctrl+Z undoes the whole pass
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Make Open Scenes Static");
        int group = Undo.GetCurrentGroup();

        int changed = MakeStatic(OpenSceneRoots(), dryRun: false, out int skippedMoving, out int skippedInactive);
        Undo.CollapseUndoOperations(group);
        Debug.Log($"Auto Static: made {changed} objects static. Left alone: {skippedMoving} moving, {skippedInactive} inactive.");
    }

    [MenuItem("Tools/Static/Preview Make Open Scenes Static")]
    static void PreviewOpenScenes()
    {
        List<GameObject> roots = OpenSceneRoots();
        int changed = MakeStatic(roots, dryRun: true, out int skippedMoving, out int skippedInactive);

        // which things are left alone, and why, so the list can be checked before changing anything
        var report = new System.Text.StringBuilder();
        var reasons = new Dictionary<string, List<string>>();
        HashSet<Transform> movingRoots = FindMovingRoots(roots);
        foreach (Transform t in movingRoots)
        {
            if (t.parent != null && IsUnderMoving(t.parent, movingRoots))
                continue;

            string reason = IsMoving(t.gameObject) ? MovingReason(t.gameObject) : "pointed at by a moving script";
            if (!reasons.TryGetValue(reason, out var names))
                reasons[reason] = names = new List<string>();
            names.Add($"{t.name} ({t.GetComponentsInChildren<Transform>(true).Length})");
        }
        foreach (var pair in reasons)
            report.AppendLine($"{pair.Value.Count}x {pair.Key}: {string.Join(", ", pair.Value.GetRange(0, Mathf.Min(6, pair.Value.Count)))}");

        Debug.Log($"Auto Static preview: would make {changed} objects static. Would leave alone: {skippedMoving} moving, {skippedInactive} inactive.\n{report}");
    }

    static string MovingReason(GameObject go)
    {
        foreach (string tag in movingTags)
            if (go.CompareTag(tag))
                return "tag " + tag;

        foreach (Component c in go.GetComponents<Component>())
            if (c != null && !(c is Transform) && IsMovingComponent(c))
                return c.GetType().Name;
        return "?";
    }

    // ---- the rules ----

    // True for an object that moves at runtime, so it (and everything below it) must not be static
    public static bool IsMoving(GameObject go)
    {
        foreach (string tag in movingTags)
            if (go.CompareTag(tag))
                return true;

        foreach (Component c in go.GetComponents<Component>())
            if (c != null && IsMovingComponent(c))
                return true;
        return false;
    }

    static bool IsMovingComponent(Component c)
    {
        return c is Animator || c is Animation || c is Rigidbody || c is CharacterController
            || c is UnityEngine.Animations.IConstraint || c is Canvas || c is Camera || c is Light
            || c is ParticleSystem || c is SkinnedMeshRenderer || c is Cloth
            || movingScripts.Contains(c.GetType().Name);
    }

    // The tops of everything that moves under these roots, plus what their scripts point at
    // (a door's hinge can sit outside the door's own hierarchy)
    static HashSet<Transform> FindMovingRoots(IEnumerable<GameObject> roots)
    {
        var moving = new HashSet<Transform>();

        foreach (GameObject root in roots)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (!IsMoving(t.gameObject))
                    continue;

                moving.Add(t);

                foreach (MonoBehaviour script in t.GetComponents<MonoBehaviour>())
                {
                    if (script == null)
                        continue;

                    SerializedProperty p = new SerializedObject(script).GetIterator();
                    while (p.Next(true))
                    {
                        if (p.propertyType != SerializedPropertyType.ObjectReference || p.objectReferenceValue == null)
                            continue;

                        Transform target = p.objectReferenceValue is GameObject g ? g.transform
                            : (p.objectReferenceValue as Component)?.transform;

                        // scene objects only (not prefabs or assets), and not its own parents
                        if (target != null && target.gameObject.scene.IsValid() && !t.IsChildOf(target))
                            moving.Add(target);
                    }
                }
            }
        }
        return moving;
    }

    static bool IsUnderMoving(Transform t, HashSet<Transform> movingRoots)
    {
        for (Transform p = t; p != null; p = p.parent)
            if (movingRoots.Contains(p))
                return true;
        return false;
    }

    // Makes everything under the roots fully static, except moving things and inactive objects.
    // Returns how many objects changed.
    static int MakeStatic(List<GameObject> roots, bool dryRun, out int skippedMoving, out int skippedInactive)
    {
        HashSet<Transform> movingRoots = FindMovingRoots(roots);
        skippedMoving = 0;
        skippedInactive = 0;
        int changed = 0;

        foreach (GameObject root in roots)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (IsUnderMoving(t, movingRoots))
                {
                    skippedMoving++;
                    continue;
                }

                // hidden things might be switched on by a script later: leave them
                if (!t.gameObject.activeInHierarchy)
                {
                    skippedInactive++;
                    continue;
                }

                if (SetFullyStatic(t.gameObject, true, dryRun))
                    changed++;
            }
        }
        return changed;
    }

    // Same as ticking (or unticking) the Static box in the Inspector, with undo
    static bool SetFullyStatic(GameObject go, bool isStatic, bool dryRun = false)
    {
        StaticEditorFlags before = GameObjectUtility.GetStaticEditorFlags(go);
        bool alreadyDone = isStatic ? before == AllFlags : before == 0;
        if (alreadyDone)
            return false;

        if (dryRun)
            return true;

        Undo.RecordObject(go, isStatic ? "Make Static" : "Make Not Static");
        GameObjectUtility.SetStaticEditorFlags(go, isStatic ? AllFlags : 0);
        PrefabUtility.RecordPrefabInstancePropertyModifications(go);
        return true;
    }

    static readonly StaticEditorFlags AllFlags = (StaticEditorFlags)~0;

    static List<GameObject> OpenSceneRoots()
    {
        var roots = new List<GameObject>();
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (scene.isLoaded)
                roots.AddRange(scene.GetRootGameObjects());
        }
        return roots;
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
            switch (stream.GetEventType(i))
            {
                case ObjectChangeKind.CreateGameObjectHierarchy:
                    stream.GetCreateGameObjectHierarchyEvent(i, out var created);
                    OnPlaced(EditorUtility.InstanceIDToObject(created.instanceId) as GameObject);
                    break;

                case ObjectChangeKind.ChangeGameObjectStructure:
                    stream.GetChangeGameObjectStructureEvent(i, out var changed);
                    OnComponentsChanged(EditorUtility.InstanceIDToObject(changed.instanceId) as GameObject);
                    break;
            }
        }
    }
#pragma warning restore CS0618

    static bool InScene(GameObject go)
    {
        // only scene objects: in prefab mode this would change the prefab for every scene
        return go != null && go.scene.IsValid() && !EditorUtility.IsPersistent(go)
            && PrefabStageUtility.GetPrefabStage(go) == null;
    }

    // A new object was placed: make it static unless it (or what it's placed under) moves
    static void OnPlaced(GameObject go)
    {
        if (!InScene(go) || IsUnderMoving(go.transform.parent, FindMovingParents(go.transform.parent)))
            return;

        HashSet<Transform> movingRoots = FindMovingRoots(new List<GameObject> { go });
        foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            if (!IsUnderMoving(t, movingRoots))
                SetFullyStatic(t.gameObject, true);
    }

    // A component was added: if the object moves now, it can't stay static
    static void OnComponentsChanged(GameObject go)
    {
        if (!InScene(go) || !IsMoving(go))
            return;

        foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            SetFullyStatic(t.gameObject, false);
    }

    static HashSet<Transform> FindMovingParents(Transform parent)
    {
        var moving = new HashSet<Transform>();
        for (Transform p = parent; p != null; p = p.parent)
            if (IsMoving(p.gameObject))
                moving.Add(p);
        return moving;
    }
}
