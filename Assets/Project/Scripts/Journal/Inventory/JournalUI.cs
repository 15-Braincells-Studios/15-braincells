using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;

public class JournalUI : MonoBehaviour
{
    public GameObject journal;
    public MonoBehaviour playerMovement;

    public Image selectedItemImage;
    public TMP_Text itemName;
    public TMP_Text itemDescription;
    [SerializeField] private FootstepAudio footstepAudio;
    [Header("On top of the accuse screen")]
    [Tooltip("Found in the journal if left empty.")]
    public JournalTabs tabs;
    [Tooltip("Found in the journal if left empty.")]
    public SuspectListUI suspectList;
    [Tooltip("Found in the scene if left empty. While its screen is open, the journal key opens the journal on top of it.")]
    public AccuseManager accuseManager;

    private InputAction openInventoryAction;
    public bool IsOpen { get; private set; }
    public GameObject userFeedback;
    private bool userFeedbackWasActive;

    // Set while the journal is open on top of the accuse screen. Runs when it closes again,
    // with the picked character id (null when nothing was picked, or when just reading).
    private Action<string> onClosedOnTop;

    // True while the journal is open on top of the accuse screen (reading or picking)
    public bool IsOnTop => onClosedOnTop != null;

    // True while the accuse screen waits for the player to choose a target or culprit
    public bool IsPicking { get; private set; }

    // While open on top of the accuse screen: where evidence chosen on the clue and conversation pages goes.
    // Null otherwise, and then those pages show nothing extra.
    public EvidencePicker Evidence { get; private set; }

    // Raised when Evidence changes, so the clue and conversation pages can show or hide their evidence controls
    public event Action EvidenceModeChanged;

    void Start()
    {
        openInventoryAction = InputSystem.actions.FindAction("OpenJournal");

        if (accuseManager == null)
            accuseManager = FindFirstObjectByType<AccuseManager>(FindObjectsInactive.Include);
        

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        if (playerMovement != null)
            playerMovement.enabled = true;
        SetOpen(false);
    }

    void Update()
    {
        // Don't open the journal on top of the pause menu
        if (Time.timeScale == 0f) return;
        
        if (openInventoryAction.WasPressedThisFrame())
        {
            footstepAudio.SetFootstepsEnabled(false);

            if (IsOpen)
                Close();
            // The accuse screen is open: it hides itself and opens the journal on top
            else if (accuseManager != null && accuseManager.IsAccuseScreenOpen)
                accuseManager.OpenJournal();
            else
                SetOpen(true);
        }
    }

    // Called by PauseMenuManager when Escape is pressed.
    // On top of the accuse screen this goes back to it (and cancels a pick).
    public void Close()
    {
        if (IsOnTop)
        {
            FinishOnTop(null);
            return;
        }

        if (IsOpen) SetOpen(false);
        footstepAudio.SetFootstepsEnabled(true);
    }

    // Opens the journal on top of the accuse screen, just to read.
    // onClosed runs when the player closes it again (journal key or Escape).
    // evidence (optional) lets the player choose evidence on the clue and conversation pages meanwhile.
    public void OpenOnTop(Action onClosed, EvidencePicker evidence = null)
    {
        BeginOnTop(_ => onClosed?.Invoke(), evidence);
    }

    // Opens the journal on the clue page (the Evidence tab) to choose evidence for the accuse screen.
    // Only the evidence, conversation and bookmark tabs can be used until it closes again.
    public void OpenToPickEvidence(Action onClosed, EvidencePicker evidence)
    {
        BeginOnTop(_ => onClosed?.Invoke(), evidence);

        if (tabs != null)
        {
            tabs.SetEvidenceOnly(true);
            tabs.OpenClues();
        }
    }

    // Opens the journal on the suspects page so the player can choose someone for the accuse screen.
    // onDone gets the chosen character id, or null when the player closes the journal without choosing.
    public void OpenToPickSuspect(string confirmText, string currentId, Action<string> onDone, EvidencePicker evidence = null)
    {
        BeginOnTop(onDone, evidence);

        if (tabs != null)
            tabs.OpenSuspects();
        else
            Debug.LogWarning("JournalUI: no JournalTabs found, can't open the suspects page.");

        if (suspectList != null)
        {
            IsPicking = true;
            suspectList.BeginPick(confirmText, currentId, FinishOnTop);
        }
        else
        {
            Debug.LogWarning("JournalUI: no SuspectListUI found, nothing can be picked.");
        }
    }

    private void BeginOnTop(Action<string> onClosed, EvidencePicker evidence)
    {
        // Journal was already open the normal way: close that first so the cursor/HUD bookkeeping stays right
        if (IsOpen && !IsOnTop)
            SetOpen(false);

        if (tabs == null) tabs = FindFirstObjectByType<JournalTabs>(FindObjectsInactive.Include);
        if (suspectList == null) suspectList = FindFirstObjectByType<SuspectListUI>(FindObjectsInactive.Include);

        onClosedOnTop = onClosed;
        Evidence = evidence;
        EvidenceModeChanged?.Invoke();
        SetOpen(true);
    }

    private void FinishOnTop(string characterId)
    {
        Action<string> done = onClosedOnTop;

        if (IsPicking && suspectList != null)
            suspectList.EndPick();
        IsPicking = false;

        // Every tab usable again for the next time the journal opens
        if (tabs != null)
            tabs.SetEvidenceOnly(false);

        // Still on top here, so SetOpen leaves the cursor and player alone (the accuse screen owns them)
        SetOpen(false);
        onClosedOnTop = null;

        Evidence = null;
        EvidenceModeChanged?.Invoke();

        done?.Invoke(characterId);
    }

    private void SetOpen(bool open)
    {
        IsOpen = open;

        journal.SetActive(open);

        if (open)
        {
            if (tabs == null)
                tabs = FindFirstObjectByType<JournalTabs>(FindObjectsInactive.Include);

            if (tabs != null)
            {
                MenuNavigation.UsingMouse = false;
                tabs.SelectCurrentTab();
            }
        }

        if (userFeedback != null)
        {
            if (open)
            {
                userFeedbackWasActive = userFeedback.activeSelf;
                userFeedback.SetActive(false);
            }
            else
            {
                userFeedback.SetActive(userFeedbackWasActive);
            }
        }

        // Opened from the accuse screen: that screen already freed the cursor, froze the player and hid the HUD
        if (IsOnTop) return;

        Cursor.visible = open;
        Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;

        if (playerMovement != null)
            playerMovement.enabled = !open;

        // No crosshair or prompts while the journal is open
        if (open) PlayerHud.Hide(this);
        else PlayerHud.Show(this);
    }

    public void ShowItem(InventoryItem item)
    {
        selectedItemImage.sprite = item.itemImage;
        selectedItemImage.enabled = true;

        itemName.text = item.itemName;
        itemDescription.text = item.description;
    }
}
