using System;
using Unity.VisualScripting;
using UnityEngine;
using TMPro;
using System.Collections;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using Project.Scripts.Core;
using Unity.Cinemachine;
using UnityEngine.SceneManagement;

public class PauseMenuManager : MonoBehaviour
{
	[Header("Menus closed by Escape")]
	[SerializeField] private ItemInspector itemInspector;
	[SerializeField] private JournalUI journalUI;
    [Header("Pause Menu Panels")]
    [SerializeField] private GameObject pauseMenuPanel;
    [SerializeField] private GameObject howToPlayPanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject quitConfirmationPanel;

    [Header("Pause Menu Text")]
    [SerializeField] private TMP_Text pauseTitleText;
    [SerializeField] private TMP_Text resumeButtonText;
    [SerializeField] private TMP_Text howToPlayButtonText;
    [SerializeField] private TMP_Text settingsButtonText;
    [SerializeField] private TMP_Text quitButtonText;

    [Header("Quit Confirmation Text")]
    [SerializeField] private TMP_Text quitQuestionText;
    [SerializeField] private TMP_Text yesButtonText;
    [SerializeField] private TMP_Text noButtonText;
    
    [Header("Game Settings")]
    [SerializeField] private string menuSceneName = "MainMenuScene";
    
    [SerializeField] private JournalAudio journalAudio;

	[SerializeField] private FootstepAudio footstepAudio;

    private string mainMenuScene;
    // static so other systems (like tutorial popups) can check it without a reference
    public static bool IsPaused { get; private set; }
    private InputAction _escapeAction;
	public PlayerMovement player;

    private void Start()
    {
        // Make sure the game starts unpaused.
        Time.timeScale = 1f;
        IsPaused = false;
        
        // using the new input systems interact button esc for keyboard
        _escapeAction = InputSystem.actions.FindAction("Escape");
        _escapeAction.Enable();

        // The menu canvas is a prefab, so it can't keep references to scene objects.
        // If a field is left empty in the Inspector, look the menu up in the scene.
        if (itemInspector == null) itemInspector = FindFirstObjectByType<ItemInspector>();
        if (journalUI == null) journalUI = FindFirstObjectByType<JournalUI>();
        // Accuse doors need no reference: AccuseDoor.Current is whichever one is open

        // Hide all pause panels when the game starts.
        pauseMenuPanel.SetActive(false);
        howToPlayPanel.SetActive(false);
        quitConfirmationPanel.SetActive(false);

        // Listen for language changes.
        Localization.OnLanguageChanged += UpdateAllText;

        UpdateAllText();
    }

    private void OnDestroy()
    {
        Localization.OnLanguageChanged -= UpdateAllText;

        // Prevent the game from remaining paused
        // if this object gets destroyed.
        Time.timeScale = 1f;
        IsPaused = false;
    }
    
    private void Update()
    {
	    if (!_escapeAction.WasPressedThisFrame()) return;

	    // The player has signed (review or result screen is showing): don't pause or close on top of it
	    if (AccuseDoor.AnyAccused) return;

	    if (!IsPaused)
	    {
		    // Close whatever menu is open first, and only pause if nothing was open
		    if (itemInspector != null && itemInspector.IsOpen)
		    {
			    itemInspector.CloseInspect();
			    return;
		    }

		    // Journal open on top of the accuse screen: close it (and cancel a pick), back to the accuse screen
		    if (journalUI != null && journalUI.IsOnTop)
		    {
			    journalUI.Close();
			    return;
		    }

		    if (AccuseDoor.Current != null)
		    {
			    AccuseDoor.Current.CloseAccuseScreen();
			    return;
		    }

		    if (journalUI != null && journalUI.IsOpen)
		    {
			    journalUI.Close();             
			    return;
		    }
		    PauseGame();
	    }
	    else if (settingsPanel.activeSelf || howToPlayPanel.activeSelf || quitConfirmationPanel.activeSelf)
		    ShowPauseMenu();
	    else
		    ResumeGame();
    }
    
    // PAUSE GAME
    public void PauseGame()
    {
        IsPaused = true;

        Time.timeScale = 0f;

        // Stop walking and looking around, and show the mouse so the buttons can be clicked
        if (player != null) player.SetCanMove(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        pauseMenuPanel.SetActive(true);
        howToPlayPanel.SetActive(false);
		settingsPanel.SetActive(false);
        quitConfirmationPanel.SetActive(false);
        PlayerHud.Hide(this);
        journalAudio.PlayJournalOpen();
		footstepAudio.SetFootstepsEnabled(false);
    }

    // RESUME GAME
    public void ResumeGame()
    {
        IsPaused = false;
        Time.timeScale = 1f;

        // Give control back and hide the mouse again (also when Resume is clicked instead of Escape)
        if (player != null) player.SetCanMove(true);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        pauseMenuPanel.SetActive(false);
        howToPlayPanel.SetActive(false);
		settingsPanel.SetActive(false);
        quitConfirmationPanel.SetActive(false);
        PlayerHud.Show(this);
		footstepAudio.SetFootstepsEnabled(true);
    }

    public void ShowSettings()
    {
	    journalAudio.PlayJournalClose();
        pauseMenuPanel.SetActive(false);
    	settingsPanel.SetActive(true);
    	howToPlayPanel.SetActive(false);
  	 	quitConfirmationPanel.SetActive(false);
        
    }

    // HOW TO PLAY
    public void ShowHowToPlay()
    {
        pauseMenuPanel.SetActive(false);
    	settingsPanel.SetActive(false);
    	howToPlayPanel.SetActive(true);
    	quitConfirmationPanel.SetActive(false);
	    journalAudio.PlayPageTurn();
    }

    // QUIT CONFIRMATION
    public void ShowQuitConfirmation()
    {
        pauseMenuPanel.SetActive(false);
		settingsPanel.SetActive(false);
		howToPlayPanel.SetActive(false);
        quitConfirmationPanel.SetActive(true);
        journalAudio.PlayPageTurn();
    }

    public void CancelQuit()
    {
        ShowPauseMenu();
        journalAudio.PlayPageTurn();
    }

    public void ConfirmQuit()
    {
	    Time.timeScale = 1f;
	    SceneLoader.Load("MainMenuScene");
    }

	public void BackFromSettings()
	{
     	settingsPanel.SetActive(false);
    	pauseMenuPanel.SetActive(true);
	    journalAudio.PlayPageTurn();
 	}

	public void BackFromHowToPlay()
	{
    	howToPlayPanel.SetActive(false);
   	 	pauseMenuPanel.SetActive(true);
        journalAudio.PlayPageTurn();
	}

    // SHOW PAUSE MENU
    public void ShowPauseMenu()
    {
        pauseMenuPanel.SetActive(true);
        howToPlayPanel.SetActive(false);
		settingsPanel.SetActive(false);
        quitConfirmationPanel.SetActive(false);
        journalAudio.PlayPageTurn();
    }

    // LOCALIZATION
    public void UpdateAllText()
    {
        if (pauseTitleText != null)
            pauseTitleText.text = Localization.Get("pause_title");

        if (resumeButtonText != null)
            resumeButtonText.text = Localization.Get("pause_resume");

        if (howToPlayButtonText != null)
            howToPlayButtonText.text = Localization.Get("pause_how_to_play");
        
         if (settingsButtonText != null)
                settingsButtonText.text = Localization.Get("pause_settings");

        if (quitButtonText != null)
            quitButtonText.text = Localization.Get("pause_quit");
	
        if (quitQuestionText != null)
            quitQuestionText.text = Localization.Get("pause_quit_question");

        if (yesButtonText != null)
            yesButtonText.text = Localization.Get("menu_yes");

        if (noButtonText != null)
            noButtonText.text = Localization.Get("menu_no");
    }
}
