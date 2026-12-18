using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class ControllerScroll : MonoBehaviour
{
    public ScrollRect scrollRect;
    private InputAction scrollAction;

    void Start()
    {
        scrollAction = InputSystem.actions.FindAction("Scroll");
    }

    void Update()
    {
        Vector2 input = scrollAction.ReadValue<Vector2>();
        scrollRect.verticalNormalizedPosition += input.y * 0.01f;
    }
}