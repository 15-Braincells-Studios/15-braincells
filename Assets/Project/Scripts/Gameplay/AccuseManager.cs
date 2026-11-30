using UnityEngine;
using Project.Scripts.Core;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using FifteenBraincells.MurderGenerator.Output;

public class AccuseManager : MonoBehaviour
{


    [Header("References")]
    public ClueManager clueManager;
    public ResultScreen resultScreen;
    public Timer timer;
    public AccuseDoor accuseDoor;
    
    [Header("Dropdowns")]
    public TMP_Dropdown targetDropdown;
    public TMP_Dropdown culpritDropdown;
    
    [Header("Evidence")]
    public EvidencePicker evidencePicker;
    [Tooltip("Points for each correct piece of evidence the player hands in (there are 5 per case).")]
    public int pointsPerEvidence = 500;

    [Header("Review (shown after signing)")]
    [Tooltip("Shown in place of the target dropdown after signing. If empty, the dropdown is just locked.")]
    public TMP_Text targetAnswerText;
    [Tooltip("Shown in place of the culprit dropdown after signing. If empty, the dropdown is just locked.")]
    public TMP_Text culpritAnswerText;
    [Tooltip("Hidden after signing.")]
    public GameObject signButton;
    [Tooltip("Hidden after signing, so the player can't back out.")]
    public GameObject closeButton;
    [Tooltip("Shown after signing. Its OnClick should call AccuseManager.ContinueToResults.")]
    public GameObject continueButton;
    [Tooltip("Colour of a correct answer or correct evidence after signing.")]
    public Color correctColor = new Color32(0x2E, 0x6B, 0x2F, 0xFF); // dark green, same as the result screen
    [Tooltip("Colour of a wrong answer or wrong evidence after signing.")]
    public Color wrongColor = new Color32(0x8B, 0x1E, 0x1E, 0xFF);   // dark red, same as the result screen

    [Header("Optional")]
    [Tooltip("Keep your old rule: also require all clue items to be collected. Turn off until supporting evidence is implemented.")]
    public bool requireAllClues = false;

    private const int PointsPerAnswer = 1000;
    private const string PlaceholderText = "{ Select Character }";
    private readonly List<string> optionIds = new List<string>();

    // Filled in when the player signs, shown when they press Continue
    private bool hasSigned;
    private bool won;
    private bool targetCorrect;
    private bool culpritCorrect;
    private int evidencePoints;
    private int score;
    
    private void Start()
    {
        BuildCharacterList();
        PopulateDropdown(targetDropdown);
        PopulateDropdown(culpritDropdown);
    }
    
    private void PopulateDropdown(TMP_Dropdown dropdown)
    {
        if (dropdown == null) return;

        dropdown.ClearOptions();

        var options = new List<TMP_Dropdown.OptionData>
        {
            new TMP_Dropdown.OptionData(PlaceholderText)
        };

        foreach (string id in optionIds)
            options.Add(new TMP_Dropdown.OptionData(CaseManager.Instance.GetDisplayName(id)));

        dropdown.AddOptions(options);
        dropdown.value = 0;
        dropdown.RefreshShownValue();
    }
    
    private string GetSelectedID(TMP_Dropdown dropdown)
    {
        if (dropdown == null || dropdown.value == 0) return null;
        int index = dropdown.value - 1;
        return index < optionIds.Count ? optionIds[index] : null;
    }

    // Sign button. Checks the answers and switches the canvas to review mode;
    // the result screen only comes after Continue.
    public void Accuse()
    {
        if (hasSigned) return;

        string selectedTarget = GetSelectedID(targetDropdown);
        string selectedCulprit = GetSelectedID(culpritDropdown);
        
        if (selectedTarget == null || selectedCulprit == null)
        {
            Debug.Log("Select both a target and a culprit before signing.");
            return;
        }
        
        // Check if there is a case
        CaseManager cases = CaseManager.Instance;
        if (cases == null || !cases.HasCase)
        {
            Debug.LogError("AccuseManager: no case has been generated, can't check the accusation.");
            return;
        }
        
        // Get the answer from the generator
        Solution solution = cases.Level.Solution;
        string correctTargetID  = solution.Victim.Id;
        string correctCulpritID = solution.Suspect.Id;

        targetCorrect = selectedTarget == correctTargetID;
        culpritCorrect = selectedCulprit == correctCulpritID;

        int evidenceCorrect = CountCorrectEvidence();
        evidencePoints = evidenceCorrect * pointsPerEvidence;

        score = (targetCorrect ? PointsPerAnswer : 0) + (culpritCorrect ? PointsPerAnswer : 0) + evidencePoints;
        won = targetCorrect && culpritCorrect;
        hasSigned = true;

        // The case is closed: no backing out, and the clock stops while the player reads
        accuseDoor.LockAccusation();
        timer.StopTimer();

        EnterReviewMode(correctTargetID, correctCulpritID);
    }

    // Continue button (only visible after signing). Closes the canvas and shows the result.
    public void ContinueToResults()
    {
        if (!hasSigned) return;

        accuseDoor.FinishAccusation();
        resultScreen.Show(won, targetCorrect, culpritCorrect, PointsPerAnswer, evidencePoints, score);

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        Time.timeScale = 0f;
    }

    // Turns the filled-in form into a read-only, marked report
    private void EnterReviewMode(string correctTargetID, string correctCulpritID)
    {
        ShowAnswer(targetDropdown, targetAnswerText, targetCorrect, correctTargetID);
        ShowAnswer(culpritDropdown, culpritAnswerText, culpritCorrect, correctCulpritID);

        if (evidencePicker != null)
            evidencePicker.ShowSelectedOnly(correctColor, wrongColor);

        if (signButton != null) signButton.SetActive(false);
        if (closeButton != null) closeButton.SetActive(false);
        if (continueButton != null) continueButton.SetActive(true);
    }

    // Swap a dropdown for a plain text with the chosen name, marked right (green) or wrong (red).
    // A wrong answer is struck through, with the right name after it: "Chef → Prince"
    private void ShowAnswer(TMP_Dropdown dropdown, TMP_Text answerText, bool correct, string correctID)
    {
        if (dropdown == null) return;

        if (answerText == null)
        {
            dropdown.interactable = false;
            return;
        }

        string chosen = dropdown.options[dropdown.value].text;

        if (correct)
        {
            answerText.color = correctColor;
            answerText.text = chosen;
        }
        else
        {
            string rightName = CaseManager.Instance.GetDisplayName(correctID);
            string green = ColorUtility.ToHtmlStringRGBA(correctColor);

            answerText.color = wrongColor;
            answerText.text = $"<s>{chosen}</s>  <color=#{green}>→ {rightName}</color>";

            // "wrong → right" can be wider than the dropdown was; let it run on instead of being cut off
            answerText.overflowMode = TextOverflowModes.Overflow;
        }

        answerText.gameObject.SetActive(true);
        dropdown.gameObject.SetActive(false);
    }
    
    // How many of the selected clues are one of the case's 5 pieces of evidence.
    // Items and fixed dialogue lines have no generator clue, so they never count.
    private int CountCorrectEvidence()
    {
        if (evidencePicker == null)
            return 0;

        return evidencePicker.Selected
            .Where(EvidencePicker.IsRealEvidence)
            .Select(clue => clue.generatorClue)
            .Distinct()
            .Count();
    }

    private bool AllCluesCollected()
    {
        InventoryItemData[] importantItems =
            FindObjectsByType<InventoryItemData>(FindObjectsSortMode.None);

        foreach (InventoryItemData item in importantItems)
        {
            string itemName = Localization.Get(item.itemID + "_name");

            bool found = clueManager.clues.Exists(clue =>
                clue.clueName == itemName &&
                clue.clueType == "Item");

            if (!found)
            {
                Debug.Log("Missing clue item: " + item.itemID);
                return false;
            }
        }

        return true;
    }
    
    private void BuildCharacterList()
    {
        optionIds.Clear();

        CaseManager cases = CaseManager.Instance;
        if (cases == null || cases.Database == null)
        {
            Debug.LogError("AccuseManager: no CaseManager or generator data, dropdowns will be empty.");
            return;
        }

        foreach (var character in cases.Database.Characters)
            optionIds.Add(character.Id);
    }
}