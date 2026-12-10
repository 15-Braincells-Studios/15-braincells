using UnityEngine;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class BookmarkClueListUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public GameObject bookmarkCluePrefab;
    public Transform bookmarkClueList;
    public BookmarkManager bookmarkManager;
    public GameObject rightPageClue;
    public GameObject rightPageConversation;
    public GameObject cluesCategoryButton;

    public Image clueImage;
    public TMP_Text clueName;
    public TMP_Text clueDescription;

    [Header("Evidence (journal opened from the accuse screen)")]
    [Tooltip("Shown under the clue while the journal is open on top of the accuse screen. Adds or removes the shown clue as evidence.")]
    public Button evidenceButton;
    public TMP_Text evidenceButtonLabel;
    [Tooltip("{0} = the evidence counter, e.g. [2/5]")]
    public string addEvidenceText = "Add as evidence {0}";
    [Tooltip("{0} = the evidence counter, e.g. [2/5]")]
    public string removeEvidenceText = "Remove from evidence {0}";
    [Tooltip("Shown (and the button locked) when 5 other pieces are already chosen. {0} = the counter.")]
    public string fullEvidenceText = "Evidence is full {0}";

    private JournalUI journalUI;
    private ClueData shownClue;

    // Where chosen evidence goes; null when the journal is opened the normal way
    private EvidencePicker Evidence => journalUI != null ? journalUI.Evidence : null;

    private void Awake()
    {
        journalUI = GetComponentInParent<JournalUI>(true);

        if (evidenceButton != null)
        {
            evidenceButton.onClick.RemoveAllListeners();
            evidenceButton.onClick.AddListener(ToggleShownClueAsEvidence);
        }
    }

    private void Start()
    {
        // The journal is a prefab, so it can't link to the BookmarkManager in the scene. Find it instead.
        if (bookmarkManager == null)
            bookmarkManager = FindFirstObjectByType<BookmarkManager>();

        RefreshBookmarkList();
    }

    // Evidence may have been chosen on another page meanwhile
    private void OnEnable()
    {
        if (journalUI != null)
            journalUI.EvidenceModeChanged += RefreshEvidence;

        RefreshEvidence();
    }

    private void OnDisable()
    {
        if (journalUI != null)
            journalUI.EvidenceModeChanged -= RefreshEvidence;
    }

    public void ToggleCluesCategory()
    {
        bookmarkClueList.gameObject.SetActive(
            !bookmarkClueList.gameObject.activeSelf
        );
    }
    // Creates the list of bookmarked clues
    public void RefreshBookmarkList()
    {
        foreach (Transform child in bookmarkClueList)
        {
            Destroy(child.gameObject);
        }

        // No BookmarkManager in this scene: show no bookmarks instead of crashing
        bool hasBookmarks = bookmarkManager != null && bookmarkManager.bookmarkedClues.Count > 0;

        cluesCategoryButton.SetActive(hasBookmarks);

        if (!hasBookmarks)
        {
            return;
        }

        EvidencePicker evidence = Evidence;

        foreach (ClueData clue in bookmarkManager.bookmarkedClues)
        {
            GameObject entry = Instantiate(bookmarkCluePrefab, bookmarkClueList);

            BookmarkClueEntryUI entryUI = entry.GetComponent<BookmarkClueEntryUI>();
            entryUI.Setup(clue, this);
            entryUI.SetEvidenceMark(evidence != null && evidence.IsSelected(clue));
        }
    }

    // Displays the selected bookmarked clue
    public void ShowClue(ClueData clue)
    {
        shownClue = clue;

        rightPageClue.SetActive(true);
        rightPageConversation.SetActive(false);

        clueImage.sprite = clue.clueImage;
        clueImage.enabled = clue.clueImage != null;

        clueName.text = clue.clueName;
        clueDescription.text = clue.description;

        RefreshEvidence();
    }

    private void ToggleShownClueAsEvidence()
    {
        if (Evidence == null || shownClue == null) return;

        Evidence.ToggleClue(shownClue);
        RefreshEvidence();
    }

    // Shows the evidence button and tints the chosen clues, only while the accuse screen is open
    private void RefreshEvidence()
    {
        EvidencePicker evidence = Evidence;

        JournalEvidenceUI.RefreshButton(evidenceButton, evidenceButtonLabel, evidence, shownClue,
            addEvidenceText, removeEvidenceText, fullEvidenceText);

        foreach (Transform child in bookmarkClueList)
        {
            BookmarkClueEntryUI entry = child.GetComponent<BookmarkClueEntryUI>();
            if (entry != null)
                entry.SetEvidenceMark(evidence != null && evidence.IsSelected(entry.Clue));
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
        Button button = cluesCategoryButton.GetComponent<Button>();
        if (button == null) return;

        Image buttonImage = button.targetGraphic as Image;
        if (buttonImage == null) return;

        Color color = buttonImage.color;
        color.a = alpha;
        buttonImage.color = color;
    }
}
