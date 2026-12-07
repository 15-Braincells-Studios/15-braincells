using Project.Scripts.Core;
using TMPro;
using UnityEngine;

// One "key + what it does" row in a tutorial popup. The key text follows the device
// the player last used (E on keyboard, Square/X on a controller).
public class TutorialControlRow : MonoBehaviour
{
    [SerializeField] private TMP_Text keyText;
    [SerializeField] private TMP_Text labelText;

    private TutorialData.ControlHint hint;

    public void Setup(TutorialData.ControlHint controlHint)
    {
        hint = controlHint;
        labelText.text = hint.label;
        Refresh();
    }

    private void OnEnable()
    {
        InputPrompts.OnDeviceChanged += Refresh;
    }

    private void OnDisable()
    {
        InputPrompts.OnDeviceChanged -= Refresh;
    }

    private void Refresh()
    {
        if (hint == null) return;

        bool onKeyboard = InputPrompts.LastDevice is UnityEngine.InputSystem.Keyboard;
        keyText.text = onKeyboard && !string.IsNullOrEmpty(hint.keyboardOverride)
            ? hint.keyboardOverride
            : InputPrompts.GetBindingText(hint.actionName);
    }
}
