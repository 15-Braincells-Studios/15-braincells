using System;
using UnityEngine;

// Which models get a far-away version on their own (see AutoLod.cs).
// One rule per model: the detailed meshes it is for, the low version to show at a distance, and when to switch.
// Edit it with Tools > LOD > Edit Rules.
public class AutoLodRules : ScriptableObject
{
    public enum Align
    {
        Top,     // the low version's top lines up with the detailed one: floors
        Center   // their centres line up: walls and props
    }

    [Serializable]
    public class Rule
    {
        [Tooltip("Short name, only for the log")]
        public string name;

        [Tooltip("The detailed meshes this rule is for: the mesh in the object's MeshFilter")]
        public Mesh[] nearMeshes;

        [Tooltip("The model or prefab to show far away. Its first mesh and its materials are used.")]
        public GameObject lowModel;

        [Tooltip("Switch to the low version when the object is smaller than this part of the screen height (0.2 = 20%)")]
        [Range(0.01f, 1f)]
        public float switchAt = 0.2f;

        public Align align = Align.Top;
    }

    public Rule[] rules = new Rule[0];
}
