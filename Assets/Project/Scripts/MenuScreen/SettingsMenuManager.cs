
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;
using TMPro;
using Project.Scripts.Core;
using Unity.Cinemachine;

public class SettingsMenuManager : MonoBehaviour
{
    [Header("Settings Panels")] [SerializeField]
    private GameObject audioSettingsPanel;
    
    [SerializeField] private GameObject graphicsSettingsPanel;
    [SerializeField] private GameObject gameplaySettingsPanel;
    [SerializeField] private GameObject accessibilitySettingsPanel;

    [Header("Audio Settings")] [SerializeField]
    private AudioMixer audioMixer;

    [SerializeField] private Slider masterVolumeSlider;
    [SerializeField] private Slider musicVolumeSlider;
    [SerializeField] private Slider soundEffectsSlider;
    [SerializeField] private Slider dialogueSlider;

    [Tooltip("Slider position (0-1) that plays sounds at their normal volume. This is also the default.")]
    [SerializeField, Range(0.1f, 1f)] private float normalVolumePosition = 0.8f;

    [Tooltip("How many dB louder than normal the sound gets with the slider all the way up.")]
    [SerializeField, Range(0f, 20f)] private float maxVolumeBoostDb = 10f;

    [Header("Graphics Settings")] [SerializeField]
    private TMP_Dropdown windowModeDropdown;

    [SerializeField] private TMP_Dropdown resolutionDropdown;
    [SerializeField] private TMP_Dropdown qualityDropdown;
    [SerializeField] private TMP_Dropdown fpsDropdown;
    [SerializeField] private Toggle performanceStatsToggle;

    [Header("Gameplay Settings")] [SerializeField]
    private Slider cameraSensitivitySlider;

    [Header("Accessibility Settings")] [SerializeField]
    private Slider backgroundOpacitySlider;
        
    [Header("Localization")]

    [SerializeField] private TMP_Text audioButtonText;
    [SerializeField] private TMP_Text graphicsButtonText;
    [SerializeField] private TMP_Text gameplayButtonText;
    [SerializeField] private TMP_Text accessibilityButtonText;
    [SerializeField] private TMP_Text backButtonText;

    [SerializeField] private TMP_Text settingsTitleText;
    [SerializeField] private TMP_Text masterVolumeText;
    [SerializeField] private TMP_Text musicVolumeText;
    [SerializeField] private TMP_Text soundEffectsText;
    [SerializeField] private TMP_Text dialogueText;

    [SerializeField] private TMP_Text windowText;
    [SerializeField] private TMP_Text ResolutionText;
    [SerializeField] private TMP_Text QualityText;
    [SerializeField] private TMP_Text fovText;
    [SerializeField] private TMP_Text performanceStatsText;
    [SerializeField] private TMP_Text fpsText;

    [SerializeField] private TMP_Text camerasensitivityText;
    [SerializeField] private TMP_Text languageText;
    
    [SerializeField] private TMP_Text subtitleText;
    [SerializeField] private TMP_Text subtitleBackgroundOpacityText;
    
    [Header("Camera Settings")]
    [SerializeField] private Slider fovSlider;

    [Header("FOV Range")]
    [SerializeField] private float defaultFOV = 90f;
    public float minFOV = 60f;
    public float maxFOV = 110f;
    

    
    private Resolution[] resolutions;
    
    private CameraSettings cameraSettings;
    
    private void Awake()
    {
        // Done first and on its own, so an error elsewhere in the settings setup can't block it.
        SetupPerformanceStatsToggle();
        SetupFpsDropdown();
    }

    // FRAME RATE
    // Saved as the frame rate itself: 0 = VSync, -1 = unlimited, anything else = cap.

    private const string FpsKey = "FpsLimit";
    private static readonly int[] FpsOptions = { 0, 30, 60, 120, 144, -1 };

    private static int SavedFps => PlayerPrefs.GetInt(FpsKey, 0);

    // Applies the saved frame rate when the game starts, before any settings panel is opened.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void ApplySavedFps()
    {
        ApplyFps(SavedFps);
    }

    // targetFrameRate is ignored while VSync is on, so VSync is switched off for every option except "VSync".
    private static void ApplyFps(int fps)
    {
        QualitySettings.vSyncCount = fps == 0 ? 1 : 0;
        Application.targetFrameRate = fps > 0 ? fps : -1;
    }

    private void SetupFpsDropdown()
    {
        if (fpsDropdown == null)
        {
            Debug.LogWarning("[FPS] No dropdown assigned on " + name);
            return;
        }

        RefreshFpsLabels();
        fpsDropdown.onValueChanged.RemoveListener(SetFps);
        fpsDropdown.onValueChanged.AddListener(SetFps);
    }

    // Rebuilt when the language changes, so "VSync" and "Unlimited" are translated
    private void RefreshFpsLabels()
    {
        if (fpsDropdown == null)
            return;

        var labels = new System.Collections.Generic.List<string>();
        foreach (int fps in FpsOptions)
        {
            if (fps == 0)
                labels.Add(Localization.Get("settings_fps_vsync"));
            else if (fps < 0)
                labels.Add(Localization.Get("settings_fps_unlimited"));
            else
                labels.Add(fps.ToString());
        }

        fpsDropdown.ClearOptions();
        fpsDropdown.AddOptions(labels);

        int index = System.Array.IndexOf(FpsOptions, SavedFps);
        fpsDropdown.SetValueWithoutNotify(index >= 0 ? index : 0);
        fpsDropdown.RefreshShownValue();
    }

    public void SetFps(int index)
    {
        int fps = FpsOptions[Mathf.Clamp(index, 0, FpsOptions.Length - 1)];
        ApplyFps(fps);
        PlayerPrefs.SetInt(FpsKey, fps);
    }

    private void SetupPerformanceStatsToggle()
    {
        if (performanceStatsToggle == null)
        {
            Debug.LogWarning("[PerformanceStats] No toggle assigned on " + name);
            return;
        }

        performanceStatsToggle.SetIsOnWithoutNotify(PerformanceStatsOverlay.IsEnabled);
        performanceStatsToggle.onValueChanged.RemoveListener(SetShowPerformanceStats);
        performanceStatsToggle.onValueChanged.AddListener(SetShowPerformanceStats);
    }

    private void Start()
    {
        Localization.OnLanguageChanged += UpdateAllText;

        SetupResolutionDropdown();
        SetupQualityDropdown();

        LoadSettings();
		SetupAudioSliders();
        ShowAudioSettings();

        UpdateAllText();
        fovConfig();
    }

    private void OnDestroy()
    {
        Localization.OnLanguageChanged -= UpdateAllText;
    }
    
    
    private void fovConfig()
    {
        // Is null in the main menu (no player there); that's fine, we just save the value
        cameraSettings = FindFirstObjectByType<CameraSettings>();

        // Changing minValue/maxValue clamps the slider's value and fires onValueChanged.
        // The slider also calls UpdateFOV from the inspector, so without this guard the clamp
        // (0 -> minFOV) would save that FOV over the player's own setting.
        configuringFov = true;
        fovSlider.minValue = minFOV;
        fovSlider.maxValue = maxFOV;
        fovSlider.SetValueWithoutNotify(PlayerPrefs.GetFloat("FOV", 70f));
        configuringFov = false;

        fovSlider.onValueChanged.RemoveListener(UpdateFOV);
        fovSlider.onValueChanged.AddListener(UpdateFOV);
    }

    private bool configuringFov;

    //update the fov slider and adjust it in realtime
    public void UpdateFOV(float value)
    {
        if (configuringFov)
            return;

        PlayerPrefs.SetFloat("FOV", value);
            PlayerPrefs.Save();
        
        if (cameraSettings != null)
            cameraSettings.Apply(value);
    }
    
    // CATEGORY SWITCHING

    public void ShowAudioSettings()
    {
        audioSettingsPanel.SetActive(true);
        graphicsSettingsPanel.SetActive(false);
        gameplaySettingsPanel.SetActive(false);
        accessibilitySettingsPanel.SetActive(false);
    }

    public void ShowGraphicsSettings()
    {
        audioSettingsPanel.SetActive(false);
        graphicsSettingsPanel.SetActive(true);
        gameplaySettingsPanel.SetActive(false);
        accessibilitySettingsPanel.SetActive(false);
    }

    public void ShowGameplaySettings()
    {
        audioSettingsPanel.SetActive(false);
        graphicsSettingsPanel.SetActive(false);
        gameplaySettingsPanel.SetActive(true);
        accessibilitySettingsPanel.SetActive(false);
    }

    public void ShowAccessibilitySettings()
    {
        audioSettingsPanel.SetActive(false);
        graphicsSettingsPanel.SetActive(false);
        gameplaySettingsPanel.SetActive(false);
        accessibilitySettingsPanel.SetActive(true);
    }

    // AUDIO SETTINGS

    // Exposed parameter names in MainAudioMixer. These must match the mixer exactly.
    private const string MasterMixerParam = "MasterV";
    private const string MusicMixerParam = "Music";
    private const string SfxMixerParam = "SFX";
    private const string DialogueMixerParam = "Dialogue";

    // PlayerPrefs keys the volumes are saved under. Used for both saving and loading.
    private const string MasterVolumeKey = "Master";
    private const string MusicVolumeKey = "Music";
    private const string SfxVolumeKey = "SFX";
    private const string DialogueVolumeKey = "Dialogue";

    private void SetMixerVolume(string parameter, float value)
    {
        if (audioMixer == null)
            return; // no mixer yet, so skip the audio; the value is still saved to PlayerPrefs

        if (!audioMixer.SetFloat(parameter, SliderToDecibels(value)))
            Debug.LogWarning($"[Audio] '{parameter}' is not an exposed parameter on {audioMixer.name}");
    }

    // Below normalVolumePosition the slider turns the sound down (down to -80 dB, silent, at 0).
    // Above it the slider turns the sound up, reaching +maxVolumeBoostDb at the end.
    private float SliderToDecibels(float value)
    {
        if (value <= normalVolumePosition)
            return Mathf.Max(20f * Mathf.Log10(Mathf.Max(value, 0.0001f) / normalVolumePosition), -80f);

        float boost = (value - normalVolumePosition) / (1f - normalVolumePosition);
        return Mathf.Lerp(0f, maxVolumeBoostDb, boost);
    }

    public void SetMasterVolume(float value)
    {
        SetMixerVolume(MasterMixerParam, value);
        PlayerPrefs.SetFloat(MasterVolumeKey, value);
    }

    public void SetMusicVolume(float value)
    {
        SetMixerVolume(MusicMixerParam, value);
        PlayerPrefs.SetFloat(MusicVolumeKey, value);
    }

    public void SetSoundEffectsVolume(float value)
    {
        SetMixerVolume(SfxMixerParam, value);
        PlayerPrefs.SetFloat(SfxVolumeKey, value);
    }

    public void SetDialogueVolume(float value)
    {
        SetMixerVolume(DialogueMixerParam, value);
        PlayerPrefs.SetFloat(DialogueVolumeKey, value);
    }

	private void SetupAudioSliders()
	{
    	masterVolumeSlider.onValueChanged.AddListener(SetMasterVolume);
    	musicVolumeSlider.onValueChanged.AddListener(SetMusicVolume);
    	soundEffectsSlider.onValueChanged.AddListener(SetSoundEffectsVolume);
    	dialogueSlider.onValueChanged.AddListener(SetDialogueVolume);
	}

    // GRAPHICS SETTINGS
	public void SetWindowMode(int index)
	{
		FullScreenMode mode;

		switch (index)
		{
    		case 0:
        		// Windowed
        		mode = FullScreenMode.Windowed;
        	break;

    		case 1:
        		// Fullscreen Borderless
        		mode = FullScreenMode.FullScreenWindow;
   		    break;

    		case 2:
        		// Exclusive Fullscreen
        		mode = FullScreenMode.ExclusiveFullScreen;
        	break;

    		default:
        		mode = FullScreenMode.Windowed;
        		index = 0;
        	break;
		}

		Screen.fullScreenMode = mode;

		PlayerPrefs.SetInt("WindowMode", index);
		PlayerPrefs.Save();
	}


    private void SetupResolutionDropdown()
    {
        resolutions = Screen.resolutions;

        resolutionDropdown.ClearOptions();

        System.Collections.Generic.List<string> options =
            new System.Collections.Generic.List<string>();

        int currentResolutionIndex = 0;

        for (int i = 0; i < resolutions.Length; i++)
        {
            string option =
                resolutions[i].width + " x " +
                resolutions[i].height;

            if (!options.Contains(option))
            {
                options.Add(option);
            }

            if (resolutions[i].width == Screen.currentResolution.width &&
                resolutions[i].height == Screen.currentResolution.height)
            {
                currentResolutionIndex = options.IndexOf(option);
            }
        }

        resolutionDropdown.AddOptions(options);
        resolutionDropdown.value = currentResolutionIndex;
        resolutionDropdown.RefreshShownValue();
    }

    private void SetupQualityDropdown()
    {
        qualityDropdown.ClearOptions();

        qualityDropdown.AddOptions(
            new System.Collections.Generic.List<string>(
                QualitySettings.names
            )
        );

        qualityDropdown.value = QualitySettings.GetQualityLevel();
        qualityDropdown.RefreshShownValue();
    }

    public void SetResolution(int index)
    {
        if (resolutions == null || resolutions.Length == 0)
            return;

        // Use the unique resolutions displayed in the dropdown.
        string selected = resolutionDropdown.options[index].text;

        string[] dimensions = selected.Split('x');

        int width = int.Parse(dimensions[0].Trim());
        int height = int.Parse(dimensions[1].Trim());

        Screen.SetResolution(
            width,
            height,
            Screen.fullScreenMode
        );

        PlayerPrefs.SetInt("ResolutionWidth", width);
        PlayerPrefs.SetInt("ResolutionHeight", height);
    }

    public void SetQuality(int index)
    {
        QualitySettings.SetQualityLevel(index);
        ApplyFps(SavedFps); // a quality level brings its own VSync setting, which would undo the frame rate choice

        PlayerPrefs.SetInt("Quality", index);
    }

    public void SetShowPerformanceStats(bool show)
    {
        PerformanceStatsOverlay.SetEnabled(show);
    }

    // GAMEPLAY SETTINGS

    public void SetCameraSensitivity(float value)
    {
        PlayerPrefs.SetFloat("CameraSensitivity", value);

        // Your camera controller can read this value.
    }

    // ACCESSIBILITY SETTINGS

    public void SetBackgroundOpacity(float value)
    {
        PlayerPrefs.SetFloat("BackgroundOpacity", value);

        // Apply this to your subtitle background image.
    }

    public void SetSubtitleSize(int size)
    {
        PlayerPrefs.SetInt("SubtitleSize", size);
    }
    
    
    // LOAD SAVED SETTINGS

    private void LoadSettings()
    {
        // AUDIO
        // Default is the "normal volume" position, so the slider has room to go louder.
        float master = PlayerPrefs.GetFloat(MasterVolumeKey, normalVolumePosition);
        float music = PlayerPrefs.GetFloat(MusicVolumeKey, normalVolumePosition);
        float sfx = PlayerPrefs.GetFloat(SfxVolumeKey, normalVolumePosition);
        float dialogue = PlayerPrefs.GetFloat(DialogueVolumeKey, normalVolumePosition);

        masterVolumeSlider.SetValueWithoutNotify(master);
        musicVolumeSlider.SetValueWithoutNotify(music);
        soundEffectsSlider.SetValueWithoutNotify(sfx);
        dialogueSlider.SetValueWithoutNotify(dialogue);

        SetMixerVolume(MasterMixerParam, master);
        SetMixerVolume(MusicMixerParam, music);
        SetMixerVolume(SfxMixerParam, sfx);
        SetMixerVolume(DialogueMixerParam, dialogue);

        // WINDOW MODE
		int windowMode = PlayerPrefs.GetInt("WindowMode", 0);

		// Make sure the saved index is valid.
		windowMode = Mathf.Clamp(windowMode, 0, 2);

		windowModeDropdown.SetValueWithoutNotify(windowMode);
		windowModeDropdown.RefreshShownValue();

		SetWindowMode(windowMode);

        // RESOLUTION
        int savedWidth = PlayerPrefs.GetInt(
            "ResolutionWidth",
            Screen.currentResolution.width
        );

        int savedHeight = PlayerPrefs.GetInt(
            "ResolutionHeight",
            Screen.currentResolution.height
        );

        for (int i = 0; i < resolutionDropdown.options.Count; i++)
        {
            string option = resolutionDropdown.options[i].text;
            string[] dimensions = option.Split('x');

            int width = int.Parse(dimensions[0].Trim());
            int height = int.Parse(dimensions[1].Trim());

            if (width == savedWidth && height == savedHeight)
            {
                resolutionDropdown.SetValueWithoutNotify(i);

                Screen.SetResolution(
                    width,
                    height,
                    Screen.fullScreenMode
                );

                break;
            }
        }

        // QUALITY
        int quality = PlayerPrefs.GetInt(
            "Quality",
            QualitySettings.GetQualityLevel()
        );

        quality = Mathf.Clamp(
            quality,
            0,
            QualitySettings.names.Length - 1
        );

        qualityDropdown.SetValueWithoutNotify(quality);
        QualitySettings.SetQualityLevel(quality);

        // FRAME RATE (after quality, which resets VSync)
        ApplyFps(SavedFps);

        // GAMEPLAY
        float sensitivity = PlayerPrefs.GetFloat(
            "CameraSensitivity",
            1f
        );

        cameraSensitivitySlider.SetValueWithoutNotify(sensitivity);

        // ACCESSIBILITY
        float opacity = PlayerPrefs.GetFloat(
            "BackgroundOpacity",
            1f
        );

        backgroundOpacitySlider.SetValueWithoutNotify(opacity);
    }

    public void UpdateAllText()
    {
        settingsTitleText.text = Localization.Get("menu_settings");

        audioButtonText.text = Localization.Get("settings_audio");
        graphicsButtonText.text = Localization.Get("settings_graphics");
        gameplayButtonText.text = Localization.Get("settings_gameplay");
        accessibilityButtonText.text = Localization.Get("settings_accessibility");
        backButtonText.text=  Localization.Get("back");

        masterVolumeText.text = Localization.Get("master_vol");
        musicVolumeText.text = Localization.Get("music_vol");
        soundEffectsText.text = Localization.Get("sfx_vol");
        dialogueText.text = Localization.Get("dialogue_vol");

        masterVolumeText.text = Localization.Get("master_vol");
        musicVolumeText.text = Localization.Get("music_vol");
        soundEffectsText.text = Localization.Get("sfx_vol");
        dialogueText.text = Localization.Get("dialogue_vol");

        camerasensitivityText.text = Localization.Get("camera_sensitivity");
        languageText.text = Localization.Get("language");
        
        subtitleText.text = Localization.Get("subtitle_text");
        subtitleBackgroundOpacityText.text = Localization.Get("background_opacity_text");

        if (performanceStatsText != null)
            performanceStatsText.text = Localization.Get("show_performance_stats");

        if (fpsText != null)
            fpsText.text = Localization.Get("settings_fps");
        RefreshFpsLabels();
    }
}
