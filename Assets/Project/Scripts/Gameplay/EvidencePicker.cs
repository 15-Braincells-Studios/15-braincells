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

    public List<ClueData> Selected { get; } = new List<ClueData>();

    public bool HasSelected(string clueID) => Selected.Exists(c => c.clueID == clueID);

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

    // Review mode after signing: hide every row that wasn't picked and lock the rest.
    // Only the rows change, never this GameObject: OnEnable -> Rebuild() would clear Selected.
    public void ShowSelectedOnly()
    {
        foreach (Transform child in listParent)
        {
            EvidenceEntryUI entry = child.GetComponent<EvidenceEntryUI>();
            if (entry == null) continue;

            bool keep = Selected.Contains(entry.Clue);
            child.gameObject.SetActive(keep);
            if (keep) entry.Lock();
        }

        // The list got shorter, so jump back to the top
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)listParent);
        ScrollRect scrollRect = listParent.GetComponentInParent<ScrollRect>();
        if (scrollRect != null)
            scrollRect.verticalNormalizedPosition = 1f;
    }

    void RefreshText()
    {
        if (selectedText != null)
            selectedText.text = $"[{Selected.Count}/{maxSelected}]";
    }
}