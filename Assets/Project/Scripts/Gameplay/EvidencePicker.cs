using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EvidencePicker : MonoBehaviour
{
    public ClueManager clueManager;
    [Tooltip("Optional: found automatically if left empty. Its conversation lines are listed as evidence too.")]
    public ConversationListUI conversationListUI;
    public Transform listParent;
    public EvidenceEntryUI entryPrefab;
    public TMP_Text selectedText;

    [Tooltip("Every case has exactly 5 pieces of evidence: when/where, method, fake alibi, contradiction, motive.")]
    public int maxSelected = 5;
    [Tooltip("Counter text. {0} = how many are selected, {1} = the maximum.")]
    public string counterFormat = "[{0}/{1}]";

    [Header("Review (after signing)")]
    [Tooltip("Replaces the [x/5] counter after signing.")]
    public string reviewHeading = "Submitted evidence:";
    [Tooltip("The evidence lines copy font, style and colour from this text so they look written, like the answers (use TargetAnswer).")]
    public TMP_Text reviewStyle;
    [Tooltip("Font size of the evidence lines after signing. 0 keeps the row's own size.")]
    public float reviewFontSize = 14f;
    [Tooltip("Evidence lines longer than this end with \"...\" after signing. 0 shows the whole line.")]
    public int reviewMaxLines = 2;
    [Tooltip("The box behind the list; hidden after signing. Found on the ScrollRect if left empty.")]
    public Image listBackground;

    public List<ClueData> Selected { get; } = new List<ClueData>();

    public bool HasSelected(string clueID) => Selected.Exists(c => c.clueID == clueID);

    // True if the clue is one of the case's 5 pieces of evidence. Used for both the score and the colours.
    // Items and fixed dialogue lines have no generator clue, so they never count.
    public static bool IsRealEvidence(ClueData clue) =>
        clue.generatorClue != null && clue.generatorClue.IsEvidence;

    void OnEnable() => Rebuild();

    public void Rebuild()
    {
        foreach (Transform child in listParent)
            Destroy(child.gameObject);

        Selected.Clear();

        // Clues from the journal's clue page (items)
        if (clueManager != null)
        {
            foreach (ClueData clue in clueManager.clues)
                AddEntry(clue);
        }

        // Every line from the journal's conversations tab (the journal can be inactive, so include inactive)
        if (conversationListUI == null)
            conversationListUI = FindFirstObjectByType<ConversationListUI>(FindObjectsInactive.Include);

        if (conversationListUI != null)
        {
            foreach (ClueData clue in conversationListUI.ConversationClues)
                AddEntry(clue);
        }

        RefreshText();
    }

    private void AddEntry(ClueData clue)
    {
        EvidenceEntryUI entry = Instantiate(entryPrefab, listParent);
        entry.Setup(clue, this);
    }

    // Called by a row when it's clicked. Returns true if the clue is now selected.
    public bool ToggleClue(ClueData clue)
    {
        if (Selected.Contains(clue))
        {
            Selected.Remove(clue);
        }
        else if (Selected.Count < maxSelected)
        {
            Selected.Add(clue);
        }

        RefreshText();
        return Selected.Contains(clue);
    }

    // Review mode after signing: hide every row that wasn't picked, lock the rest,
    // and mark each picked row as real evidence (correctColor) or not (wrongColor, struck through).
    // Only the rows change, never this GameObject: OnEnable -> Rebuild() would clear Selected.
    public void ShowSelectedOnly(Color correctColor, Color wrongColor)
    {
        foreach (Transform child in listParent)
        {
            EvidenceEntryUI entry = child.GetComponent<EvidenceEntryUI>();
            if (entry == null) continue;

            bool keep = Selected.Contains(entry.Clue);
            child.gameObject.SetActive(keep);
            if (!keep) continue;

            entry.Lock(reviewStyle, reviewFontSize);
            bool correct = IsRealEvidence(entry.Clue);
            entry.MarkResult(correct, correct ? correctColor : wrongColor);
        }

        if (selectedText != null)
            selectedText.text = reviewHeading;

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
            selectedText.text = string.Format(counterFormat, Selected.Count, maxSelected);
    }
}