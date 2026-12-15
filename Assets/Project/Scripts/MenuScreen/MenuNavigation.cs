using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

// Keeps a button selected for controller and keyboard navigation.
// While the mouse is used, nothing stays selected, so only the button under the mouse
// shows its hover look. The first controller or keyboard press selects the button again.
public class MenuNavigation : MonoBehaviour
{
    // True after the mouse moved, clicked or scrolled; false after a controller or keyboard press.
    public static bool UsingMouse { get; private set; }

    private static int lastDetectedFrame = -1;

    // The button a controller should start on: the last one asked for or selected.
    private GameObject rememberedButton;
    private bool sawMouse;

    public void SelectButton(GameObject button)
    {
        if (button == null)
            return;

        rememberedButton = button;

        if (UsingMouse || !button.activeInHierarchy)
            return;

        if (EventSystem.current.currentSelectedGameObject == button)
            return;

        StartCoroutine(SelectButtonNextFrame(button));
    }

    private IEnumerator SelectButtonNextFrame(GameObject button)
    {
        yield return null;

        if (UsingMouse || button == null || !button.activeInHierarchy)
            yield break;

        EventSystem.current.SetSelectedGameObject(button);
    }

    private void Update()
    {
        DetectDevice();

        if (UsingMouse)
        {
            ClearSelectedButton();
        }
        else if (sawMouse)
        {
            // Back on controller or keyboard: show where navigation starts again.
            if (rememberedButton != null && rememberedButton.activeInHierarchy && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(rememberedButton);
        }

        sawMouse = UsingMouse;
    }

    // A click selects a button, which would keep its selected look. Drop that, but remember it.
    private void ClearSelectedButton()
    {
        var eventSystem = EventSystem.current;
        if (eventSystem == null)
            return;

        var selected = eventSystem.currentSelectedGameObject;
        if (selected == null || selected.GetComponent<Button>() == null)
            return;

        rememberedButton = selected;
        eventSystem.SetSelectedGameObject(null);
    }

    // Runs once per frame, however many MenuNavigations there are.
    private static void DetectDevice()
    {
        if (lastDetectedFrame == Time.frameCount)
            return;
        lastDetectedFrame = Time.frameCount;

        var mouse = Mouse.current;
        if (mouse != null && (mouse.delta.ReadValue().sqrMagnitude > 1f
                              || mouse.scroll.ReadValue().sqrMagnitude > 0f
                              || mouse.leftButton.wasPressedThisFrame
                              || mouse.rightButton.wasPressedThisFrame))
        {
            UsingMouse = true;
            return;
        }

        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
        {
            UsingMouse = false;
            return;
        }

        var gamepad = Gamepad.current;
        if (gamepad == null || !gamepad.wasUpdatedThisFrame)
            return;

        // Buttons, the d-pad and stick directions are all button controls on a gamepad.
        foreach (var control in gamepad.allControls)
        {
            if (control is ButtonControl button && button.wasPressedThisFrame)
            {
                UsingMouse = false;
                return;
            }
        }
    }
}
