using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ConversationEntryUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    public TMP_Text personNameText;
    public Button button;
    public Button bookmarkButton;

    private string personID;
    public string PersonID => personID;
    private ConversationListUI conversationListUI;
    private BookmarkManager bookmarkManager;

    public void Setup(string id, string displayName, ConversationListUI listUI)
    {
        personID = id;
        personNameText.text = displayName;
        conversationListUI = listUI;

        bookmarkManager = FindFirstObjectByType<BookmarkManager>();

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() =>
        {
            conversationListUI.OpenConversation(personID);
        });

        UpdateBookmarkColor();

        bookmarkButton.onClick.RemoveAllListeners();
        bookmarkButton.onClick.AddListener(() =>
        {
            bookmarkManager.ToggleConversationBookmark(personID);
            UpdateBookmarkColor();
        });
    }
    private void OnEnable()
    {
        if (bookmarkManager != null)
        {
            UpdateBookmarkColor();
        }
    }

    private void UpdateBookmarkColor()
    {
        bool isBookmarked =
            bookmarkManager.bookmarkedConversations.Contains(personID);

        Image buttonImage = bookmarkButton.GetComponent<Image>();
        buttonImage.color = isBookmarked ? Color.yellow : Color.white;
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