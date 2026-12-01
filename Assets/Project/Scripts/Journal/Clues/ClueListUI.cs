using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ClueListUI : MonoBehaviour
{
    public GameObject clueEntryPrefab;
    public Transform clueList;
    public ClueManager clueManager;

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

    // Creates a new button for a discovered clue
    public void AddClueToList(ClueData clue)
    {
        GameObject newEntry = Instantiate(clueEntryPrefab, clueList);
        ClueEntryUI entryUI = newEntry.GetComponent<ClueEntryUI>();
        entryUI.Setup(clue, this);
        entryUI.SetEvidenceMark(Evidence != null && Evidence.IsSelected(clue));
    }
    // Refreshes the visible clues using the active filter
    public void RefreshClueList()
    {
        foreach (Transform child in clueList)
        {
            Destroy(child.gameObject);
        }

        foreach (ClueData clue in clueManager.clues)
        {
            {
                AddClueToList(clue);
            }
        }
    }

    // Displays the selected clue on the right page
    public void ShowClue(ClueData clue)
    {
        shownClue = clue;

        clueImage.color = new Color(
            clueImage.color.r,
            clueImage.color.g,
            clueImage.color.b,
            1f
        );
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

        if (evidenceButton != null)
            evidenceButton.gameObject.SetActive(evidence != null && shownClue != null);

        if (evidence != null && shownClue != null && evidenceButton != null)
        {
            bool chosen = evidence.IsSelected(shownClue);
            bool full = !chosen && evidence.IsFull;

            // The notifications are on the HUD, which is hidden behind the accuse screen, so say it on the button
            evidenceButton.interactable = !full;

            if (evidenceButtonLabel != null)
            {
                string format = chosen ? removeEvidenceText : full ? fullEvidenceText : addEvidenceText;
                evidenceButtonLabel.text = string.Format(format, evidence.ShortCounterText);
            }
        }

        foreach (Transform child in clueList)
        {
            ClueEntryUI entry = child.GetComponent<ClueEntryUI>();
            if (entry != null)
                entry.SetEvidenceMark(evidence != null && evidence.IsSelected(entry.Clue));
        }
    }
}
