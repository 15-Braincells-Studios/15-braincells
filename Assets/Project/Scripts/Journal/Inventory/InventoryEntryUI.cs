using UnityEngine;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class InventoryEntryUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    public TMP_Text itemNameText;
    private InventoryItem currentItem;
    private InventoryListUI inventoryListUI;
    public Button itemButton;
    // Sets up the clickable inventory entry
    public void Setup(InventoryItem item, InventoryListUI listUI)
    {
        currentItem = item;
        inventoryListUI = listUI;

        itemNameText.text = item.itemName;

        GetComponent<Button>().onClick.AddListener(SelectItem);
    }

    public void SelectItem()
    {
        inventoryListUI.ShowItem(currentItem);
    }
    public void OnPointerEnter(PointerEventData eventData)
    {
        SetRowAlpha(1f);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        SetRowAlpha(0f);
    }
    public void OnSelect(BaseEventData eventData)
    {
        SetRowAlpha(1f);
    }

    public void OnDeselect(BaseEventData eventData)
    {
        SetRowAlpha(0f);
    }
    private void SetRowAlpha(float alpha)
    {
        if (itemButton == null) return;

        Image buttonImage = itemButton.targetGraphic as Image;
        if (buttonImage == null) return;

        Color color = buttonImage.color;
        color.a = alpha;
        buttonImage.color = color;
    }
}