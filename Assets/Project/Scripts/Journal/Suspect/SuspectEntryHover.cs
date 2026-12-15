using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SuspectEntryHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Button entryButton;

    public void OnPointerEnter(PointerEventData eventData)
    {
        SetAlpha(1f);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        SetAlpha(0f);
    }

    private void SetAlpha(float alpha)
    {
        Image buttonImage = entryButton.targetGraphic as Image;
        if (buttonImage == null) return;

        Color color = buttonImage.color;
        color.a = alpha;
        buttonImage.color = color;
    }
}