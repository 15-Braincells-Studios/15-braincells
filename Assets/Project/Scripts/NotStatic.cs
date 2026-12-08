using UnityEngine;

/// <summary>
/// Marker: put this on an object (or prefab root) that moves and must never be made static.
/// Also counts for all its children. Read by the auto-static tool in Assets/Editor/AutoStatic.cs.
/// Only needed for moving things the tool doesn't already know about (doors, drawers, clues,
/// inspectable items, NPCs, torches, lights and so on are skipped on their own).
/// </summary>
[DisallowMultipleComponent]
[AddComponentMenu("Tools/Not Static")]
public class NotStatic : MonoBehaviour { }
