using UnityEngine;
using Project.Scripts.Core;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine.UI;
using FifteenBraincells.MurderGenerator.Output;

public class AccuseManager : MonoBehaviour
{


    [Header("References")]
    public ClueManager clueManager;
    public ResultScreen resultScreen;
    public Timer timer;
    [Tooltip("Optional. Any AccuseDoor in the scene works: the one the player opened is used.")]
    public AccuseDoor accuseDoor;
    
    [Header("Target / culprit (picked in the journal)")]
    [Tooltip("Clicking it opens the journal on the suspects page to choose the target. Hooked up in code, leave its OnClick empty.")]
    public Button targetButton;
    [Tooltip("Shows the chosen target on the button.")]
    public TMP_Text targetLabel;
    [Tooltip("Clicking it opens the journal on the suspects page to choose the culprit. Hooked up in code, leave its OnClick empty.")]
    public Button culpritButton;
    [Tooltip("Shows the chosen culprit on the button.")]
    public TMP_Text culpritLabel;
    [Tooltip("Found in the scene if left empty.")]
    public JournalUI journalUI;
    
    [Header("Evidence")]
    public EvidencePicker evidencePicker;
    [Tooltip("Points for each correct piece of evidence the player hands in (there are 5 per case). Also given for a failed case.")]
    public int pointsPerEvidence = 500;

    [Header("Scoring")]
    [Tooltip("For a weak or strong case (target and culprit both right).")]
    public int caseSolvedPoints = 2000;
    [Tooltip("Correct evidence needed, with the right target and culprit, for a strong case. Less is a weak case.")]
    public int strongCaseEvidence = 4;
    [Tooltip("Strong case bonus = base + perStreak * streak (strong cases in a row, this one included).")]
    public int strongBonusBase = 500;
    public int strongBonusPerStreak = 500;

    [Header("Review (shown after signing)")]
    [Tooltip("Shown in place of the target button after signing. If empty, the button is just locked.")]
    public TMP_Text targetAnswerText;
    [Tooltip("Shown in place of the culprit button after signing. If empty, the button is just locked.")]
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

    // Text keys in Resources/English.json (group "Accuse Screen")
    private const string PlaceholderKey = "accuse_select_character";   // target/culprit button before a choice
    private const string PickTargetKey = "accuse_pick_target";         // journal's confirm button when choosing the target
    private const string PickCulpritKey = "accuse_pick_culprit";       // journal's confirm button when choosing the culprit

    private string selectedTargetId;
    private string selectedCulpritId;

    // True while the field holds what was checked in the journal, not something the player chose here.
    // Those follow the journal each time the screen opens; a choice made here is never overwritten.
    private bool targetFromJournal;
    private bool culpritFromJournal;

    private SuspectListUI suspectList;

    // Hides the accuse canvas while the journal is open. A CanvasGroup instead of SetActive(false),
    // because re-enabling the canvas would make the EvidencePicker rebuild and forget the chosen evidence.
    private CanvasGroup accuseCanvasGroup;

    // Filled in when the player signs, shown when they press Continue
    private bool hasSigned;
    private bool targetCorrect;
    private bool culpritCorrect;
    private CaseResult result;
    
    private void Start()
    {
        if (journalUI == null)
            journalUI = FindFirstObjectByType<JournalUI>(FindObjectsInactive.Include);

        if (targetButton != null)
            targetButton.onClick.AddListener(PickTarget);
        if (culpritButton != null)
            culpritButton.onClick.AddListener(PickCulprit);

        SetLabel(targetLabel, null);
        SetLabel(culpritLabel, null);

        AccuseDoor.AnyOpened += FillFromJournalMarks;

        // Start may only run once the accuse screen is already open (when this lives on its canvas)
        if (IsAccuseScreenOpen)
            FillFromJournalMarks();

        if (evidencePicker != null)
            evidencePicker.OpenJournalRequested += OpenJournalForEvidence;
    }

    private void OnDestroy()
    {
        AccuseDoor.AnyOpened -= FillFromJournalMarks;

        if (evidencePicker != null)
            evidencePicker.OpenJournalRequested -= OpenJournalForEvidence;
    }

    // Fills in the target and culprit the player checked in the journal's suspect list
    private void FillFromJournalMarks()
    {
        if (hasSigned) return;

        if (suspectList == null)
            suspectList = FindFirstObjectByType<SuspectListUI>(FindObjectsInactive.Include);
        if (suspectList == null) return;

        if (selectedTargetId == null || targetFromJournal)
        {
            selectedTargetId = suspectList.GetMarkedSuspect(SuspectStatusButton.Role.Target);
            targetFromJournal = selectedTargetId != null;
            SetLabel(targetLabel, selectedTargetId);
        }

        if (selectedCulpritId == null || culpritFromJournal)
        {
            selectedCulpritId = suspectList.GetMarkedSuspect(SuspectStatusButton.Role.Culprit);
            culpritFromJournal = selectedCulpritId != null;
            SetLabel(culpritLabel, selectedCulpritId);
        }
    }

    // Target button: choose the target on the journal's suspects page
    public void PickTarget()
    {
        OpenJournalToPick(Localization.Get(PickTargetKey), selectedTargetId, id =>
        {
            selectedTargetId = id;
            targetFromJournal = false;
            SetLabel(targetLabel, id);
        });
    }

    // Culprit button: choose the culprit on the journal's suspects page
    public void PickCulprit()
    {
        OpenJournalToPick(Localization.Get(PickCulpritKey), selectedCulpritId, id =>
        {
            selectedCulpritId = id;
            culpritFromJournal = false;
            SetLabel(culpritLabel, id);
        });
    }

    // True while the accuse screen is up (the journal key then opens the journal on top of it)
    public bool IsAccuseScreenOpen => AccuseDoor.Current != null;

    // The door the player opened the accuse screen at, or the assigned one as a fallback
    private AccuseDoor ActiveDoor => AccuseDoor.Current != null ? AccuseDoor.Current : accuseDoor;

    // Journal key while the accuse screen is open: read the journal on top of it.
    // Closing it (journal key or Escape) brings the accuse screen back as it was.
    public void OpenJournal()
    {
        if (!CanOpenJournal()) return;

        SetAccuseCanvasVisible(false);
        journalUI.OpenOnTop(ReturnFromJournal, evidencePicker);
    }

    // Clicking the evidence box: open the journal on its clue page to choose evidence
    public void OpenJournalForEvidence()
    {
        if (!CanOpenJournal()) return;

        SetAccuseCanvasVisible(false);
        journalUI.OpenToPickEvidence(ReturnFromJournal, evidencePicker);
    }

    private void OpenJournalToPick(string confirmText, string currentId, System.Action<string> onPicked)
    {
        if (!CanOpenJournal()) return;

        SetAccuseCanvasVisible(false);

        journalUI.OpenToPickSuspect(confirmText, currentId, id =>
        {
            // null means the player closed the journal without choosing: keep the old choice
            if (id != null)
                onPicked(id);

            ReturnFromJournal();
        }, evidencePicker);
    }

    private bool CanOpenJournal()
    {
        // Signed: the report is final, the journal stays shut
        if (hasSigned) return false;

        // Without an active journal nothing would open and the accuse screen would stay hidden
        if (journalUI == null || !journalUI.isActiveAndEnabled)
        {
            Debug.LogError("AccuseManager: no active JournalUI in the scene, can't open the journal.");
            return false;
        }

        return true;
    }

    private void ReturnFromJournal()
    {
        // The player may have changed their check marks in the journal
        FillFromJournalMarks();
        SetAccuseCanvasVisible(true);
    }

    private void SetAccuseCanvasVisible(bool visible)
    {
        if (accuseCanvasGroup == null)
        {
            AccuseDoor door = ActiveDoor;
            GameObject canvas = door != null ? door.accuseCanvas : null;
            if (canvas == null) return;

            accuseCanvasGroup = canvas.GetComponent<CanvasGroup>();
            if (accuseCanvasGroup == null)
                accuseCanvasGroup = canvas.AddComponent<CanvasGroup>();
        }

        accuseCanvasGroup.alpha = visible ? 1f : 0f;
        accuseCanvasGroup.interactable = visible;
        accuseCanvasGroup.blocksRaycasts = visible;

        // The journal may have touched the cursor; the accuse screen always needs it
        if (visible)
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }
    }

    private void SetLabel(TMP_Text label, string characterId)
    {
        if (label == null) return;

        label.text = characterId == null
            ? Localization.Get(PlaceholderKey)
            : CaseManager.Instance.GetDisplayName(characterId);
    }

    // Sign button. Checks the answers and switches the canvas to review mode;
    // the result screen only comes after Continue.
    public void Accuse()
    {
        if (hasSigned) return;

        string selectedTarget = selectedTargetId;
        string selectedCulprit = selectedCulpritId;
        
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

        hasSigned = true;

        // The case is closed: no backing out, and the clock stops while the player reads
        AccuseDoor door = ActiveDoor;
        if (door != null) door.LockAccusation();
        timer.StopTimer();

        result = ScoreCase(targetCorrect && culpritCorrect, CountCorrectEvidence(), timer.time);

        EnterReviewMode(correctTargetID, correctCulpritID);
    }

    // Continue button (only visible after signing). Closes the canvas and shows the result.
    public void ContinueToResults()
    {
        if (!hasSigned) return;

        AccuseDoor door = ActiveDoor;
        if (door != null) door.FinishAccusation();
        resultScreen.Show(result);

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        Time.timeScale = 0f;
    }

    // Failed: target or culprit wrong. Weak: both right with less than strongCaseEvidence correct evidence.
    // Strong: both right with enough evidence. Evidence points are given in every case, also a failed one.
    private CaseResult ScoreCase(bool solved, int correctEvidence, float time)
    {
        CaseResult r = new CaseResult
        {
            time = time,
            correctEvidence = correctEvidence,
            pointsPerEvidence = pointsPerEvidence,
            evidencePoints = correctEvidence * pointsPerEvidence
        };

        if (!solved)
            r.outcome = CaseOutcome.Failed;
        else if (correctEvidence >= strongCaseEvidence)
            r.outcome = CaseOutcome.Strong;
        else
            r.outcome = CaseOutcome.Weak;

        r.caseSolvedPoints = solved ? caseSolvedPoints : 0;

        if (r.outcome == CaseOutcome.Strong)
        {
            // The streak isn't kept between cases yet, so a strong case is always the first in a row
            r.streak = 1;
            r.strongBonus = strongBonusBase + strongBonusPerStreak * r.streak;
        }

        r.casePoints = r.caseSolvedPoints + r.evidencePoints + r.strongBonus;

        // The total isn't kept between cases yet either
        r.totalPoints = r.casePoints;

        return r;
    }

    // Turns the filled-in form into a read-only, marked report
    private void EnterReviewMode(string correctTargetID, string correctCulpritID)
    {
        ShowAnswer(targetButton, targetAnswerText, targetCorrect, selectedTargetId, correctTargetID);
        ShowAnswer(culpritButton, culpritAnswerText, culpritCorrect, selectedCulpritId, correctCulpritID);

        if (evidencePicker != null)
            evidencePicker.ShowSelectedOnly(correctColor, wrongColor);

        if (signButton != null) signButton.SetActive(false);
        if (closeButton != null) closeButton.SetActive(false);
        if (continueButton != null) continueButton.SetActive(true);
    }

    // Swap a pick button for a plain text with the chosen name, marked right (green) or wrong (red).
    // A wrong answer is struck through, with the right name after it: "Chef → Prince"
    private void ShowAnswer(Button button, TMP_Text answerText, bool correct, string chosenID, string correctID)
    {
        if (button == null) return;

        if (answerText == null)
        {
            button.interactable = false;
            return;
        }

        string chosen = CaseManager.Instance.GetDisplayName(chosenID);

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

            // "wrong → right" can be wider than the button was; let it run on instead of being cut off
            answerText.overflowMode = TextOverflowModes.Overflow;
        }

        answerText.gameObject.SetActive(true);
        button.gameObject.SetActive(false);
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
}