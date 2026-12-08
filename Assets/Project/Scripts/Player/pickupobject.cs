
using UnityEngine;
using UnityEngine.InputSystem;
using Project.Scripts.Core;

public class PickupObject : MonoBehaviour
{
    public Camera fpsCam;
    public float range = 3f;
    public Inventory inventory;
    public ClueManager clueManager;

    private InputAction pickupAction;
    private int raycastMask;

    void Start()
    {
        raycastMask = Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Player");
    }

    void Update()
    {
        // No picking things up while the game is paused
        if (Time.timeScale == 0f) return;

        pickupAction = InputSystem.actions.FindAction("Pickup");

        if (pickupAction != null && pickupAction.WasPressedThisFrame())
        {
            PickUp();
        }
    }

    void PickUp()
    {
        if (fpsCam == null || inventory == null)
            return;

        if (!Physics.Raycast(
            fpsCam.transform.position,
            fpsCam.transform.forward,
            out RaycastHit hit,
            range,
            raycastMask))
            return;

        Transform target = hit.transform;

        while (target != null && !target.CompareTag("pickup"))
        {
            target = target.parent;
        }

        if (target == null)
            return;

        InventoryItemData itemData =
            target.GetComponent<InventoryItemData>();

        if (itemData == null)
            itemData = target.GetComponentInChildren<InventoryItemData>();

        if (itemData == null)
        {
            Debug.LogWarning("No InventoryItemData found!");
            return;
        }

        string itemName = Localization.Get(itemData.itemID);
        string itemDescription = Localization.GetDescription(itemData.itemID);
        bool isClue = Localization.IsClue(itemData.itemID);

        // DEMO ONLY: items of the presentation case (like the toxin vial) come from its own JSON and are always evidence
        if (PresentationCase.Active != null && PresentationCase.Active.TryGetItem(itemData.itemID, out var presentationItem))
        {
            itemName = presentationItem.name;
            itemDescription = presentationItem.description;
            isClue = true;
        }

        // No picture set by hand: take one of the model that was picked up
        Sprite image = itemData.itemImage != null
            ? itemData.itemImage
            : ItemSnapshot.TakeSprite(target.gameObject);


        InventoryItem item = new InventoryItem
        {
            itemID = itemData.itemID,
            itemName = itemName,
            itemImage = image,
            description = itemDescription
        };

        if (inventory.AddItem(item))
        {
            if (isClue && clueManager != null)
            {
                ClueData clue = new ClueData
                {
                    clueID = itemData.itemID,
                    clueName = itemName,
                    clueImage = image,
                    description = itemDescription,
                    clueType = "Item"
                };

                clueManager.AddClue(clue);
            }

            Destroy(target.gameObject);

            Debug.Log("Item added to inventory: " + itemName);
        }
    }
}
