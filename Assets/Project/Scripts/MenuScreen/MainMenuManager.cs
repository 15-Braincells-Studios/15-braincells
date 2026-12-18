using UnityEngine.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using Project.Scripts.Core;

public class MainMenuManager : MonoBehaviour
{
    [Header("Menu Panels")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject playPanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject creditsPanel;
    [SerializeField] private GameObject languageSelectPanel;
    [SerializeField] private GameObject quitConfirmationPanel;
    [SerializeField] private GameObject testingLevelsPanel;
    
    [Header("Main Menu Text")]
    [SerializeField] private TMP_Text playButtonText;
    [SerializeField] private TMP_Text settingsButtonText;
    [SerializeField] private TMP_Text creditsButtonText;
    [SerializeField] private TMP_Text quitButtonText;

    // [Header("Language Settings")]
    // [SerializeField] private TMP_Text languageQuestionText;
    // [SerializeField] private TMP_Text yesButtonText;
    // [SerializeField] private TMP_Text noButtonText;

    [Header("Language Selection")]
    [SerializeField] private TMP_Dropdown languageDropdown;
    
    [Header("Play Settings")]
    [SerializeField] private TMP_Text investigationDayText;
    [SerializeField] private TMP_Text playDayButtonText;

    [SerializeField] private Image[] dayProgressDots;

    [SerializeField] private int currentDay = 5;
    [SerializeField] private int totalDays = 7;

    [SerializeField] private Color completedDayColor =
        new Color(0.85f, 0.35f, 0.10f);

    [SerializeField] private Color remainingDayColor =
        Color.gray;

   [Header("Game Settings")]
   [SerializeField] private string gameSceneName = "A MapScene 1";
   

    [Header("Testing Levels")]
    [Tooltip("Fixed cases from MurderGenerator/Data/FixedCases.")]
    [SerializeField] private TextAsset[] testLevelCases;

    [Header("Play Button Fixed Case")]
    [Tooltip("On: the Play button starts the fixed case below instead of a random one.")]
    [SerializeField] private bool usePlayButtonFixedCase;
    [SerializeField] private TextAsset playButtonFixedCase;
    
    [Header ("Menu Navigation")]
    [SerializeField] private MenuNavigation menuNavigation;
    
    [SerializeField] private GameObject playButton;
    [SerializeField] private GameObject audioButton;
    [SerializeField] private GameObject creditsButton;
    [SerializeField] private GameObject quitGameButton;
    [SerializeField] private GameObject mainMenuButton;
    [SerializeField] private GameObject testLevelButton;
    


    private string selectedLanguage;

    private void Start()
    {
        ShowMainMenu();

        Localization.OnLanguageChanged += UpdateAllText;

        UpdateAllText();
        
    }
        
    private void OnDestroy()
    {
        Localization.OnLanguageChanged -= UpdateAllText;
    }
    
    // MAIN MENU

    public void ShowMainMenu()
    {
        mainMenuPanel.SetActive(true);
        playPanel.SetActive(false);
        settingsPanel.SetActive(false);
        creditsPanel.SetActive(false);
        languageSelectPanel.SetActive(false);
        quitConfirmationPanel.SetActive(false);
        testingLevelsPanel.SetActive(false);
        
        menuNavigation.SelectButton(playButton);    
    }

    // PLAY MENU

    public void ShowPlayPanel()
    {
        mainMenuPanel.SetActive(false);
        playPanel.SetActive(true);

        UpdatePlayPanel();
    }

    private void UpdatePlayPanel()
    {
        investigationDayText.text = string.Format(
            Localization.Get("play_investigation"),
            currentDay,
            totalDays
        );

        playDayButtonText.text = string.Format(
            Localization.Get("play_day"),
            currentDay
        );

        for (int i = 0; i < dayProgressDots.Length; i++)
        {
            dayProgressDots[i].color = i < currentDay
                ? completedDayColor
                : remainingDayColor;
        }
    }

    public void PlayGame()
    {
        PlayerPrefs.SetInt("currentDay", currentDay);
        PlayerPrefs.Save();

        // Toggle on: the chosen fixed case. Toggle off: a random case.
        if (usePlayButtonFixedCase && playButtonFixedCase != null)
        {
            SelectedCase.Fixed(playButtonFixedCase);
            Debug.Log($"Starting fixed case {playButtonFixedCase.name}");
        }
        else
        {
            if (usePlayButtonFixedCase)
                Debug.LogWarning("MainMenuManager: fixed case toggle is on but no case is assigned; playing a random case.", this);
            SelectedCase.Random();
        }

        Debug.Log("Starting investigation Day " + currentDay);
        Localization.ResetSuspects();
        SceneLoader.Load(gameSceneName);
        Debug.Log("it should load scene");
    }

    // TESTING LEVELS

    public void showTestingPanel()
    {
        mainMenuPanel.SetActive(false);
        testingLevelsPanel.SetActive(true);

        menuNavigation.SelectButton(testLevelButton);
    }
    
    // Hook this up on the level buttons with the int set to 0 for Level 1, 1 for Level 2.
    public void PlayTestLevel(int index)
    {
        if (testLevelCases == null || index < 0 || index >= testLevelCases.Length || testLevelCases[index] == null)
        {
            Debug.LogError($"MainMenuManager: no fixed case assigned for test level {index + 1}.", this);
            return;
        }

        SelectedCase.Fixed(testLevelCases[index]);

        Debug.Log($"Starting test level {index + 1} ({testLevelCases[index].name})");
        Localization.ResetSuspects();
        Debug.Log($"Loading '{gameSceneName}' from {name}", this);
        SceneManager.LoadScene(gameSceneName);
        // SceneLoader.Load(gameSceneName);
    }

    // SETTINGS MENU

    public void ShowSettings()
    {
        mainMenuPanel.SetActive(false);
        settingsPanel.SetActive(true);
        
        menuNavigation.SelectButton(audioButton);  
    }

    // CREDITS MENU

    public void ShowCredits()
    {
        mainMenuPanel.SetActive(false);
        creditsPanel.SetActive(true);
        
        menuNavigation.SelectButton(creditsButton);  
    }

    // LANGUAGE SELECTION

    public void ShowLanguageSelect()
    {
        mainMenuPanel.SetActive(false);
        languageSelectPanel.SetActive(true);

        selectedLanguage = Localization.CurrentLanguage;

        Debug.Log("Current language: " + selectedLanguage);

        if (selectedLanguage == "Dutch")
        {
            languageDropdown.value = 1;
        }
        else
        {
            languageDropdown.value = 0;
        }

        languageDropdown.RefreshShownValue();

        UpdateAllText();
    } 
    private void UpdateAllText()
    {
        // Language selection
        // languageQuestionText.text = Localization.Get("language_question");
        // yesButtonText.text = Localization.Get("menu_yes");
        // noButtonText.text = Localization.Get("menu_no");

        // Main menu
        playButtonText.text = Localization.Get("menu_play");
        settingsButtonText.text = Localization.Get("menu_settings");
        creditsButtonText.text = Localization.Get("menu_credits");
        quitButtonText.text = Localization.Get("menu_quit");

        // Play menu
        UpdatePlayPanel();
    }
    
    public void ConfirmLanguage()
    {
        selectedLanguage = languageDropdown.options[languageDropdown.value].text;
        
        Localization.Load(selectedLanguage);

        Debug.Log("Selected language: " + selectedLanguage);

        UpdateAllText();
        ShowMainMenu();
    }
    

    // QUIT MENU

    public void ShowQuitConfirmation()
    {
        mainMenuPanel.SetActive(false);
        quitConfirmationPanel.SetActive(true);
        
        menuNavigation.SelectButton(quitGameButton);  
    }

    public void ConfirmQuit()
    {
        Application.Quit();
    }

    public void CancelQuit()
    {
        ShowMainMenu();
    }

    // BACK BUTTONS

    public void BackToMainMenu()
    {
        ShowMainMenu();
        
        menuNavigation.SelectButton(mainMenuButton); 
    }

    public void BackToSettings()
    {
        settingsPanel.SetActive(true);
        languageSelectPanel.SetActive(false);
    }
}
