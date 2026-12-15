using System;
using System.Collections.Generic;
using Project.Scripts.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The "Supporting Evidence" box on the accuse screen.
// The evidence itself is chosen in the journal (clue page and conversation lines);
// this box only lists what was chosen. Clicking it opens the journal.
public class EvidencePicker : MonoBehaviour
{
    // Text keys in Resources/English.json (group "Accuse Screen")
    private const string CounterKey = "accuse_evidence_counter";   // {0} = how many are selected, {1} = the maximum
    private const string EmptyKey = "accuse_evidence_empty";       // the only row while nothing is chosen yet
    private const string ReviewHeadingKey = "accuse_evidence_submitted";   // replaces the counter after signing

    public Transform listParent;
    public EvidenceEntryUI entryPrefab;
    public TMP_Text selectedText;

    [Tooltip("Every case has exactly 5 pieces of evidence: when/where, method, fake alibi, contradiction, motive.")]
    public int maxSelected = 5;
    [Tooltip("Optional: the box around the list. Clicking it opens the journal, like clicking a row.")]
    public Button openJournalButton;

    [Header("Review (after signing)")]
    [Tooltip("The evidence lines copy font, style and colour from this text so they look written, like the answers (use TargetAnswer).")]
    public TMP_Text reviewStyle;
    [Tooltip("Font size of the evidence lines after signing. 0 keeps the row's own size.")]
    public float reviewFontSize = 14f;
    [Tooltip("Evidence lines longer than this end with \"...\" after signing. 0 shows the whole line.")]
    public int reviewMaxLines = 2;
    [Tooltip("The box behind the list; hidden after signing. Found on the ScrollRect if left empty.")]
    public Image listBackground;

    public List<ClueData> Selected { get; } = new List<ClueData>();

    // Clicking the box or a row. AccuseManager opens the journal on top of the accuse screen.
    public event Action OpenJournalRequested;

    public bool IsSelected(ClueData clue) => clue != null && Selected.Contains(clue);

    // No room for more: the journal then only lets the player remove evidence
    public bool IsFull => Selected.Count >= maxSelected;

    public string CounterText => string.Format(Localization.Get(CounterKey), Selected.Count, maxSelected);

    // Just "[2/5]", for the journal's evidence button and hint
    public string ShortCounterText => $"[{Selected.Count}/{maxSelected}]";

    // True if the clue is one of the case's 5 pieces of evidence. Used for both the score and the colours.
    // Items and fixed dialogue lines have no generator clue, so they never count.
    public static bool IsRealEvidence(ClueData clue) =>
        clue.generatorClue != null && clue.generatorClue.IsEvidence;

    void Awake()
    {
        if (openJournalButton != null)
            openJournalButton.onClick.AddListener(RequestJournal);
    }

    // Only redraws the rows: the selection stays when the accuse screen is closed and opened again
    void OnEnable() => Rebuild();

    public void Rebuild()
    {
        foreach (Transform child in listParent)
            Destroy(child.gameObject);

        if (Selected.Count == 0)
        {
            Instantiate(entryPrefab, listParent).SetupPlaceholder(Localization.Get(EmptyKey), RequestJournal);
        }
        else
        {
            foreach (ClueData clue in Selected)
                Instantiate(entryPrefab, listParent).Setup(clue, RequestJournal);
        }

        RefreshText();
    }

    // Called from the journal. Returns true if the clue is chosen afterwards.
    // When full, nothing new is added (the journal says so on its button and hint).
    public bool ToggleClue(ClueData clue)
    {
        if (clue == null) return false;

        if (Selected.Contains(clue))
            Selected.Remove(clue);
        else if (!IsFull)
            Selected.Add(clue);

        // The accuse screen is only hidden (not switched off) while the journal is open, so keep its list current
        if (isActiveAndEnabled)
            Rebuild();
        else
            RefreshText();

        return Selected.Contains(clue);
    }

    private void RequestJournal() => OpenJournalRequested?.Invoke();

    // Review mode after signing: hide every row that wasn't picked, lock the rest,
    // and mark each picked row as real evidence (correctColor) or not (wrongColor, struck through).
    // Only the rows change, never this GameObject: OnEnable -> Rebuild() would redraw them.
    public void ShowSelectedOnly(Color correctColor, Color wrongColor)
    {
        if (openJournalButton != null)
            openJournalButton.interactable = false;

        foreach (Transform child in listParent)
        {
            EvidenceEntryUI entry = child.GetComponent<EvidenceEntryUI>();
            if (entry == null) continue;

            // The "{ Select evidence }" row has no clue, so it disappears here
            bool keep = IsSelected(entry.Clue);
            child.gameObject.SetActive(keep);
            if (!keep) continue;

            entry.Lock(reviewStyle, reviewFontSize);
            bool correct = IsRealEvidence(entry.Clue);
            entry.MarkResult(correct, correct ? correctColor : wrongColor);
        }

        if (selectedText != null)
            selectedText.text = Localization.Get(ReviewHeadingKey);

        ScrollRect scrollRect = listParent.GetComponentInParent<ScrollRect>();

        // Hide the box so the lines sit straight on the paper.
        // Only the image is turned off: the list can still scroll if the evidence is long.
        if (listBackground == null && scrollRect != null)
            listBackground = scrollRect.GetComponent<Image>();
        if (listBackground != null)
            listBackground.enabled = false;

        // Lay the rows out first so each label knows its width, then cut long ones to reviewMaxLines
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)listParent);
        foreach (Transform child in listParent)
        {
            EvidenceEntryUI entry = child.GetComponent<EvidenceEntryUI>();
            if (entry != null && child.gameObject.activeSelf)
                entry.LimitLines(reviewMaxLines);
        }

        // The list got shorter, so jump back to the top
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)listParent);
        if (scrollRect != null)
            scrollRect.verticalNormalizedPosition = 1f;
    }

    void RefreshText()
    {
        if (selectedText != null)
            selectedText.text = CounterText;
    }
}
