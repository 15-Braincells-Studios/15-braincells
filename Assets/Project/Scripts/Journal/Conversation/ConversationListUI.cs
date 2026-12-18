using System.Collections.Generic;
using System.Text;
using Project.Scripts.Core;
using UnityEngine;
using TMPro;
using GenClue = FifteenBraincells.MurderGenerator.Output.Clue;
public class ConversationListUI : MonoBehaviour
{
    public List<string> people = new List<string>();
    public Dictionary<string, List<string>> conversations =
        new Dictionary<string, List<string>>();
    public GameObject bookmarkIcon;
    public GameObject noConversationText;
    // Every line heard, as a clue, so it can be handed in as evidence on the accuse screen.
    // Not shown on the clue page. Not saved by Unity.
    public List<ClueData> ConversationClues { get; } = new List<ClueData>();

    public TMP_Text conversationText;
    public TMP_Text characterNameText;
    public GameObject conversationEntryPrefab;
    public Transform content;
    public TMP_Text characterRealNameText;
    
    [Header("Evidence (journal opened from the accuse screen)")]
    [Tooltip("First line of the conversation while lines can be chosen as evidence. {0} = the evidence counter, e.g. [2/5]")]
    public string evidenceHint = "Click a line to add it as evidence {0}";
    [Tooltip("First line instead of evidenceHint when no more evidence fits. {0} = the counter.")]
    public string evidenceFullHint = "Evidence is full {0}: click a highlighted line to remove it";
    // Text colour, not a <mark> box: TMP draws <mark> with the font's '_' glyph, which the journal font (Geordi) lacks.
    [Tooltip("Text colour of the lines chosen as evidence.")]
    public Color evidenceColor = new Color(0.78f, 0.18f, 0.18f, 1f);

    // The clue for each line, per person, in the same order as conversations[personID]
    private readonly Dictionary<string, List<ClueData>> lineClues = new Dictionary<string, List<ClueData>>();

    private string shownPersonID;
    private JournalUI journalUI;

    // Where chosen evidence goes; null when the journal is opened the normal way
    private EvidencePicker Evidence => journalUI != null ? journalUI.Evidence : null;

    private void Awake()
    {
        journalUI = GetComponentInParent<JournalUI>(true);
        if (journalUI != null)
            journalUI.EvidenceModeChanged += Redraw;

        // Clicks on the conversation text pick the line under the mouse
        ConversationLineClicker.Attach(conversationText, lineIndex => ToggleLineAsEvidence(shownPersonID, lineIndex));
    }

    private void OnDestroy()
    {
        if (journalUI != null)
            journalUI.EvidenceModeChanged -= Redraw;
    }

    public void AddConversation(string personID, string displayName)
    {
        // Prevent duplicate people in the list
        if (people.Contains(personID))
            return;

        people.Add(personID);
        noConversationText.SetActive(false);
        bookmarkIcon.SetActive(true);
        if (!conversations.ContainsKey(personID))
        {
            conversations[personID] = new List<string>();
        }

        GameObject entry = Instantiate(
            conversationEntryPrefab.gameObject,
            content
        );

        entry.GetComponent<ConversationEntryUI>().Setup(
            personID,
            displayName,
            this
        );
        JournalNotificationManager.Instance.ShowNotification(
            "Conversation is added to journal"
        );
        Debug.Log("New conversation added: " + displayName);
    }
    // speakerName and generatorClue are for the evidence. generatorClue is null for fixed lines from the JSON.
    public void AddConversationLine(string personID, string dialogueLine, string speakerName = null, GenClue generatorClue = null)
    {
        if (!conversations.ContainsKey(personID))
        {
            conversations[personID] = new List<string>();
        }

        if (conversations[personID].Contains(dialogueLine))
            return;

        conversations[personID].Add(dialogueLine);

        ClueData clue = new ClueData
        {
            clueID = $"{personID}_conversation_{conversations[personID].Count}",
            clueName = string.IsNullOrEmpty(speakerName) ? personID : speakerName,
            description = dialogueLine,
            clueImage = null,
            clueType = "Dialogue",
            generatorClue = generatorClue
        };

        ConversationClues.Add(clue);

        if (!lineClues.ContainsKey(personID))
            lineClues[personID] = new List<ClueData>();
        lineClues[personID].Add(clue);

        if (personID == shownPersonID)
            Redraw();
    }

    public void OpenConversation(string personID)
    {
        ShowConversation(personID);
    }
    public void ShowConversation(string personID)
    {
        if (!conversations.ContainsKey(personID))
            return;

        shownPersonID = personID;

        foreach (Transform child in content)
        {
            ConversationEntryUI entry = child.GetComponent<ConversationEntryUI>();

            if (entry != null && entry.PersonID == personID)
            {
                var suspect = System.Array.Find(Localization.Suspects, s => s.character_id == personID);

                if (suspect != null)
                    characterRealNameText.text = suspect.name;

                characterNameText.text = entry.personNameText.text;
                break;
            }
        }

        Redraw();
    }

    // Adds or removes one of the person's lines as evidence. Also used by the Bookmarks page.
    public void ToggleLineAsEvidence(string personID, int lineIndex)
    {
        EvidencePicker evidence = Evidence;
        if (evidence == null || personID == null) return;

        if (!lineClues.TryGetValue(personID, out List<ClueData> clues)) return;
        if (lineIndex < 0 || lineIndex >= clues.Count) return;

        evidence.ToggleClue(clues[lineIndex]);
        Redraw();
    }

    // The text of a person's conversation. While the accuse screen is open every line is a link
    // (so it can be clicked), the chosen lines are coloured and a hint line goes on top.
    // Also used by the Bookmarks page, so both pages look and work the same.
    public string BuildConversationText(string personID)
    {
        if (personID == null || !conversations.TryGetValue(personID, out List<string> lines))
            return "";

        EvidencePicker evidence = Evidence;
        if (evidence == null)
            return string.Join("\n\n", lines);

        lineClues.TryGetValue(personID, out List<ClueData> clues);
        string chosenColor = ColorUtility.ToHtmlStringRGBA(evidenceColor);

        StringBuilder text = new StringBuilder();
        string hint = evidence.IsFull ? evidenceFullHint : evidenceHint;
        text.Append("<i>").Append(string.Format(hint, evidence.ShortCounterText)).Append("</i>");

        for (int i = 0; i < lines.Count; i++)
        {
            bool chosen = clues != null && i < clues.Count && evidence.IsSelected(clues[i]);

            text.Append("\n\n<link=\"").Append(i).Append("\">");
            if (chosen) text.Append("<color=#").Append(chosenColor).Append('>');
            text.Append(lines[i]);
            if (chosen) text.Append("</color>");
            text.Append("</link>");
        }

        return text.ToString();
    }

    private void Redraw()
    {
        if (shownPersonID == null) return;

        conversationText.text = BuildConversationText(shownPersonID);

        ConversationLineClicker clicker = conversationText.GetComponent<ConversationLineClicker>();
        if (clicker != null)
            clicker.FitClickAreaToText();
    }
}
