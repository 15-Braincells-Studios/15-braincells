using System;
using System.Collections.Generic;
using UnityEngine;

// One tutorial popup. Make a new one with Create > Tutorial, fill it in,
// then show it with a trigger (TutorialOnStart, TutorialZone, TutorialOnEnable)
// or from code with TutorialManager.Show(tutorial).
[CreateAssetMenu(fileName = "Tutorial", menuName = "Tutorial")]
public class TutorialData : ScriptableObject
{
    [Serializable]
    public class ControlHint
    {
        [Tooltip("Action name from InputSystem_Actions, e.g. Interact. The key shown follows the device the player uses.")]
        public string actionName;

        [Tooltip("Optional: text to show on keyboard/mouse instead of the binding, e.g. \"Mouse\" for Look.")]
        public string keyboardOverride;

        [Tooltip("What the control does, e.g. \"Interact / Talk\".")]
        public string label;
    }

    [Tooltip("Used to remember that this tutorial was shown. Leave empty to use the asset name. Don't change it after release, or players see it again.")]
    [SerializeField] private string id;

    public string title;
    [TextArea(2, 6)] public string body;
    public List<ControlHint> controls = new List<ControlHint>();

    [Tooltip("Seconds the popup stays on screen (real time).")]
    [Min(1f)] public float duration = 10f;

    public string Id => string.IsNullOrEmpty(id) ? name : id;
}
