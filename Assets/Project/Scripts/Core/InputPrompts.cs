using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace Project.Scripts.Core
{
    // this code keeps track of which input device the player used last
    public static class InputPrompts
    {
        public static InputDevice LastDevice { get; private set; }
        public static event Action OnDeviceChanged;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        
        private static void Init()
        {
            // start with the keyboard, then listen for any button press on any device
            LastDevice = Keyboard.current;
            InputSystem.onAnyButtonPress.Call(OnAnyButton);
        }

        // called on every button press
        private static void OnAnyButton(InputControl control)
        {
            var device = control.device;
            
            if (device is Mouse) device = Keyboard.current;
            
            if (device == null || device == LastDevice) return;

            LastDevice = device;
            OnDeviceChanged?.Invoke();
        }

        // Returns the button name for an action on the last used device "E" on keyboard, "Square" on PlayStation, "X" on Xbox
        public static string GetDisplayName(string actionName)
        {
            var action = InputSystem.actions.FindAction(actionName);
            if (action == null) return actionName;

            // find the interact control of the last used device
            foreach (var control in action.controls)
                if (control.device == LastDevice)
                    return control.displayName;

            // no match for that device: fall back to the action's default binding name
            return action.GetBindingDisplayString();
        }

        // Like GetDisplayName, but also handles composite bindings: "W/A/S/D" for Move on keyboard
        // instead of just "W". Single buttons still give the device's own name ("Cross", "A", "E").
        public static string GetBindingText(string actionName)
        {
            var action = InputSystem.actions.FindAction(actionName);
            if (action == null || LastDevice == null) return GetDisplayName(actionName);

            var bindings = action.bindings;
            for (int i = 0; i < bindings.Count; i++)
            {
                if (!bindings[i].isComposite) continue;

                // one key per part, on the last used device: a part can have several keys
                // (W and Up Arrow both on "up"), and we only want the first one
                var parts = new List<string>();
                var keys = new List<string>();
                for (int p = i + 1; p < bindings.Count && bindings[p].isPartOfComposite; p++)
                {
                    if (parts.Contains(bindings[p].name)) continue;
                    if (InputControlPath.TryFindControl(LastDevice, bindings[p].effectivePath) == null) continue;
                    parts.Add(bindings[p].name);
                    keys.Add(action.GetBindingDisplayString(p));
                }

                if (keys.Count == 0) continue;

                // read movement keys as W/A/S/D (up, left, down, right), whatever order they're bound in
                var order = new List<string> { "up", "left", "down", "right" };
                var sorted = new List<string>();
                foreach (string part in order)
                    if (parts.Contains(part)) sorted.Add(keys[parts.IndexOf(part)]);
                for (int k = 0; k < parts.Count; k++)
                    if (!order.Contains(parts[k])) sorted.Add(keys[k]);

                return string.Join("/", sorted);
            }

            return GetDisplayName(actionName);
        }
    }
}