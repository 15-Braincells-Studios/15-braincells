using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class BookmarkConversationEntryUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    public TMP_Text personNameText;
    public Button button;
    public Button bookmarkButton;

    private string personID;
    private BookmarkConversationListUI bookmarkListUI;
    private BookmarkManager bookmarkManager;

    public void Setup(string id, string displayName, BookmarkConversationListUI listUI)
    {
        personID = id;
        bookmarkListUI = listUI;

        bookmarkManager = FindFirstObjectByType<BookmarkManager>();

        personNameText.text = displayName;

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() =>
        {
            bookmarkListUI.OpenConversation(personID);
        });

        bookmarkButton.onClick.RemoveAllListeners();
        bookmarkButton.onClick.AddListener(() =>
        {
            bookmarkManager.ToggleConversationBookmark(personID);
            bookmarkListUI.RefreshBookmarkList();
            bookmarkListUI.CheckSelectedConversation();
        });

        UpdateBookmarkColor();
    }

    private void UpdateBookmarkColor()
    {
        bool isBookmarked =
            bookmarkManager.bookmarkedConversations.Contains(personID);

        Image buttonImage = bookmarkButton.GetComponent<Image>();
        buttonImage.color = isBookmarked ? Color.yellow : Color.black;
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
        if (button == null) return;

        Image buttonImage = button.targetGraphic as Image;
        if (buttonImage == null) return;

        Color color = buttonImage.color;
        color.a = alpha;
        buttonImage.color = color;
    }
}