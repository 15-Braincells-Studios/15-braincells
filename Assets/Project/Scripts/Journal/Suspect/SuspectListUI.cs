using System;
using Project.Scripts.Core;
using UnityEngine;
using UnityEngine.UI;
using Project.Scripts.NPC;
using TMPro;

public class SuspectListUI : MonoBehaviour
{
    [SerializeField] private Transform content;
    [SerializeField] private GameObject suspectEntryPrefab;
    [SerializeField] private TMP_Text detailNameText;
    [SerializeField] private TMP_Text detailOccupationText;
    [SerializeField] private TMP_Text detailDescriptionText;
    [SerializeField] private TMP_Text detailBioText;

    [Header("Picking (from the accuse screen)")]
    [Tooltip("Shown on the detail page while the accuse screen is picking a target or culprit. " +
             "If left empty, clicking a suspect picks them straight away.")]
    [SerializeField] private Button pickButton;
    [Tooltip("The text on the pick button, e.g. \"Select as culprit\".")]
    [SerializeField] private TMP_Text pickButtonLabel;

    private SuspectData selectedSuspect;
    private Action<string> onPicked;

    // True while the accuse screen is waiting for the player to choose someone
    public bool IsPicking => onPicked != null;

    private void Awake()
    {
        if (pickButton != null)
        {
            pickButton.onClick.RemoveAllListeners();
            pickButton.onClick.AddListener(ConfirmPick);
        }

        RefreshPickButton();
    }

    private void Start()
    {
        Debug.Log("Number of suspects: " + Localization.Suspects.Length);
        CreateSuspectEntries();
    }

    private void CreateSuspectEntries()
    {
        Dialog[] dialogs = FindObjectsByType<Dialog>(FindObjectsSortMode.None);

        foreach (SuspectData suspect in Localization.Suspects)
        {
            // DEMO ONLY: the presentation case shows only its own characters
            if (PresentationCase.Active != null && !PresentationCase.Active.IsInCase(suspect.character_id))
                continue;

            GameObject entry = Instantiate(suspectEntryPrefab, content);

            SuspectEntryUI entryUI = entry.GetComponent<SuspectEntryUI>();

            Dialog matchingDialog = Array.Find(
                dialogs,
                dialog => dialog.CharacterId == suspect.character_id
            );

            if (matchingDialog != null)
            {
                entryUI.Setup(suspect, SelectSuspect);
            }
            else
            {
                Debug.LogWarning("No NPC found for: " + suspect.character_id);
            }
        }
    }

    public void RefreshSuspectEntries()
    {
        foreach (Transform child in content)
        {
            SuspectEntryUI entry = child.GetComponent<SuspectEntryUI>();

            if (entry == null)
                continue;

            SuspectData suspect = Array.Find(
                Localization.Suspects,
                s => s.character_id == entry.CharacterId
            );

            if (suspect != null)
                entry.Refresh(suspect);
        }
    }

    // The one met suspect the player checked for this role in the journal,
    // or null when nobody or more than one person is checked.
    public string GetMarkedSuspect(SuspectStatusButton.Role role)
    {
        string found = null;

        foreach (SuspectStatusButton status in content.GetComponentsInChildren<SuspectStatusButton>(true))
        {
            if (status.MarkRole != role || !status.IsChecked)
                continue;

            SuspectEntryUI entry = status.GetComponentInParent<SuspectEntryUI>(true);
            if (entry == null || string.IsNullOrEmpty(entry.CharacterId))
                continue;

            SuspectData suspect = Array.Find(Localization.Suspects, s => s.character_id == entry.CharacterId);
            if (!CanPick(suspect))
                continue;

            // Two people checked: it's not clear who the player means
            if (found != null && found != entry.CharacterId)
                return null;

            found = entry.CharacterId;
        }

        return found;
    }

    // Called by the journal when the accuse screen wants a target or culprit.
    // currentId (can be null) is shown on the detail page so the player sees who they picked before.
    public void BeginPick(string confirmText, string currentId, Action<string> picked)
    {
        onPicked = picked;

        if (pickButtonLabel != null)
            pickButtonLabel.text = confirmText;

        SuspectData current = string.IsNullOrEmpty(currentId)
            ? null
            : Array.Find(Localization.Suspects, s => s.character_id == currentId);

        if (current != null)
            ShowDetails(current);

        RefreshPickButton();
    }

    // Back to the normal journal: no pick button anymore
    public void EndPick()
    {
        onPicked = null;
        RefreshPickButton();
    }

    private void SelectSuspect(SuspectData suspect)
    {
        ShowDetails(suspect);

        // No pick button in the scene: clicking a suspect picks them right away
        if (IsPicking && pickButton == null && CanPick(suspect))
        {
            ConfirmPick();
            return;
        }

        RefreshPickButton();
    }

    private void ShowDetails(SuspectData suspect)
    {
        selectedSuspect = suspect;

        detailNameText.text = suspect.has_been_met ? suspect.name : "????";
        detailOccupationText.text = suspect.has_been_met ? suspect.occupation : "????";
        detailDescriptionText.text = suspect.has_been_met ? suspect.description : "";
        detailBioText.text = suspect.has_been_met ? suspect.bio : "????";
    }

    // Only people the player has met can be picked, so the accuse screen never reveals a "????" name
    private static bool CanPick(SuspectData suspect) => suspect != null && suspect.has_been_met;

    private void ConfirmPick()
    {
        if (!IsPicking || !CanPick(selectedSuspect)) return;

        // Clear first: the callback closes the journal, which calls EndPick again
        Action<string> picked = onPicked;
        onPicked = null;
        RefreshPickButton();

        picked(selectedSuspect.character_id);
    }

    private void RefreshPickButton()
    {
        if (pickButton != null)
            pickButton.gameObject.SetActive(IsPicking && CanPick(selectedSuspect));
    }
}
