using Project.Scripts.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class BookmarkConversationListUI : MonoBehaviour
{
    public GameObject conversationEntryPrefab;
    public Transform conversationList;
    public BookmarkManager bookmarkManager;
    public ConversationListUI conversationListUI;
    public GameObject rightPageClue;
    public GameObject rightPageConversation;
    public GameObject conversationsCategoryButton;
    public TMP_Text conversationText;
    private string selectedPersonID;

    private JournalUI journalUI;

    private void Awake()
    {
        journalUI = GetComponentInParent<JournalUI>(true);

        // While the accuse screen is open, clicking a line adds or removes it as evidence (same as the Conversations page)
        ConversationLineClicker.Attach(conversationText, lineIndex =>
        {
            if (conversationListUI == null) return;
            conversationListUI.ToggleLineAsEvidence(selectedPersonID, lineIndex);
            RedrawConversation();
        });
    }

    private void Start()
    {
        RefreshBookmarkList();
    }

    // Evidence may have been chosen on another page meanwhile
    private void OnEnable()
    {
        if (journalUI != null)
            journalUI.EvidenceModeChanged += RedrawConversation;

        RedrawConversation();
    }

    private void OnDisable()
    {
        if (journalUI != null)
            journalUI.EvidenceModeChanged -= RedrawConversation;
    }

    // Writes the selected conversation, with clickable lines while the accuse screen is open
    private void RedrawConversation()
    {
        if (selectedPersonID == null || conversationListUI == null) return;

        conversationText.text = conversationListUI.BuildConversationText(selectedPersonID);

        ConversationLineClicker clicker = conversationText.GetComponent<ConversationLineClicker>();
        if (clicker != null)
            clicker.FitClickAreaToText();
    }

    public void ToggleConversationsCategory()
    {
        conversationList.gameObject.SetActive(
            !conversationList.gameObject.activeSelf
        );
    }

    public void RefreshBookmarkList()
    {
        foreach (Transform child in conversationList)
        {
            Destroy(child.gameObject);
        }

        bool hasBookmarks =
            bookmarkManager.bookmarkedConversations.Count > 0;

        conversationsCategoryButton.SetActive(hasBookmarks);

        if (!hasBookmarks)
            return;

        foreach (string personID in bookmarkManager.bookmarkedConversations)
        {
            GameObject entry = Instantiate(
                conversationEntryPrefab,
                conversationList
            );
            string displayName = CaseManager.Instance.GetDisplayName(personID);
            // Find the person's display name from the conversation list.
            // We will connect this properly in the next step.

            BookmarkConversationEntryUI entryUI =
                entry.GetComponent<BookmarkConversationEntryUI>();

            entryUI.Setup(personID, displayName, this);
        }
    }

    public void OpenConversation(string personID)
    {
        selectedPersonID = personID;
        rightPageConversation.SetActive(true);
        rightPageClue.SetActive(false);
        
        conversationListUI.OpenConversation(personID);

        RedrawConversation();
    }
    public void CheckSelectedConversation()
    {
        if (bookmarkManager.bookmarkedConversations.Count == 0 ||
            !bookmarkManager.bookmarkedConversations.Contains(selectedPersonID))
        {
            rightPageConversation.SetActive(false);
            selectedPersonID = null;
        }
    }
    public void OnPointerEnter(PointerEventData eventData)
    {
        SetButtonAlpha(1f);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        SetButtonAlpha(0f);
    }

    private void SetButtonAlpha(float alpha)
    {
        Button button = conversationsCategoryButton.GetComponent<Button>();
        if (button == null) return;

        Image buttonImage = button.targetGraphic as Image;
        if (buttonImage == null) return;

        Color color = buttonImage.color;
        color.a = alpha;
        buttonImage.color = color;
    }
}