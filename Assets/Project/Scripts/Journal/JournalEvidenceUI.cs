using TMPro;
using UnityEngine.UI;

// Shared by the Evidence (clue) page and the Bookmarks page:
// the "Add as evidence" button under the clue that is shown on the right page.
public static class JournalEvidenceUI
{
    // Shows the button only while evidence can be chosen (journal opened from the accuse screen),
    // and writes add / remove / full on it. Full also locks it, since the HUD notifications are hidden then.
    public static void RefreshButton(Button button, TMP_Text label, EvidencePicker evidence, ClueData shownClue,
        string addText, string removeText, string fullText)
    {
        if (button == null) return;

        bool show = evidence != null && shownClue != null;
        button.gameObject.SetActive(show);
        if (!show) return;

        bool chosen = evidence.IsSelected(shownClue);
        bool full = !chosen && evidence.IsFull;

        button.interactable = !full;

        if (label != null)
        {
            string format = chosen ? removeText : full ? fullText : addText;
            label.text = string.Format(format, evidence.ShortCounterText);
        }
    }
}
