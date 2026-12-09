using UnityEngine;
using UnityEngine.InputSystem;

public class DrawerInteractor : MonoBehaviour
{
    [SerializeField] private Camera playerCamera;
    [SerializeField] private float interactRange = 3f;

    private InputAction interactAction;
    private int raycastMask;

    private void Start()
    {
        interactAction = InputSystem.actions.FindAction("Interact");

        raycastMask = Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Player");
    }

    private void Update()
    {
        // Nothing opens while the game is paused
        if (Time.timeScale == 0f) return;

        if (!interactAction.WasPressedThisFrame()) return;

        Openable openable = FindLookedAtOpenable();
        if (openable != null) openable.Toggle();
    }

    Openable FindLookedAtOpenable()
    {
        if (playerCamera == null)
            return null;

        // shoot a ray from the middle of the screen
        if (!Physics.Raycast(playerCamera.transform.position, playerCamera.transform.forward, out RaycastHit hit, interactRange, raycastMask))
            return null;

        // find a Drawer, Hinge, ... on the hit object or one of its parents
        return hit.collider.GetComponentInParent<Openable>();
    }
}
