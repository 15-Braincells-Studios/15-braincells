using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class BookmarkCategoryHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private Image buttonImage;

    private void Awake()
    {
        buttonImage = GetComponent<Button>().targetGraphic as Image;
    }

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
        if (buttonImage == null) return;

        Color color = buttonImage.color;
        color.a = alpha;
        buttonImage.color = color;
    }
}