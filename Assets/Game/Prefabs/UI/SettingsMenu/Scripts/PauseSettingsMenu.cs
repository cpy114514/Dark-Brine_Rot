using System;
using System.Collections.Generic;
using Mavis;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>A plain black-and-white pause/settings menu adapted to this game's systems.</summary>
public sealed class PauseSettingsMenu : MonoBehaviour
{
    const string Prefix = "DarkBrine.Settings.";
    const string RecommendedDefaultsKey = Prefix + "RecommendedDefaultsV1";
    static readonly int[] FrameLimits = { 30, 60, 120, 144, -1 };
    static readonly int[] ShadowResolutions = { 1024, 2048, 4096 };
    static readonly string[] SectionNames =
    {
        "GAMEPLAY", "CONTROLS", "AUDIO", "DISPLAY", "GRAPHICS"
    };

    [Serializable]
    public sealed class OptionControl
    {
        public string key;
        public Button button;
        public Slider slider;
        public TextMeshProUGUI value;
    }

    public static bool IsOpen { get; private set; }
    static PauseSettingsMenu active;
    static int consumedFrame = -1;
    [NonSerialized] bool bindingsReady;
    [Serializable] struct LightShadowState { public Light light; public LightShadows shadows; }
    [SerializeField, HideInInspector] List<LightShadowState> lightShadowStates = new();

    [Header("Screen")]
    [Tooltip("Use this instance only as the settings overlay on the title screen.")]
    public bool mainMenuSettingsOnly;
    public CanvasGroup overlay;
    public GameObject homePanel;
    public GameObject settingsPanel;
    public TextMeshProUGUI sectionTitle;
    public TextMeshProUGUI footerHint;
    public Button resumeButton;
    public Button settingsButton;
    public Button quitButton;
    public TextMeshProUGUI quitLabel;
    public Button backButton;
    public Button applyButton;
    public Button defaultsButton;
    public Button[] sectionTabs;
    public TextMeshProUGUI[] sectionTabLabels;
    public GameObject[] sectionPanels;
    public List<OptionControl> options = new();

    [Serializable]
    struct Settings
    {
        public float masterVolume;
        public float sensitivity;
        public float fieldOfView;
        public float cameraDistance;
        public float renderScale;
        public float shadowDistance;
        public float lodBias;
        public bool invertY;
        public bool fullscreen;
        public bool vsync;
        public bool postProcessing;
        public bool shadows;
        public bool bloom;
        public bool vignette;
        public bool motionBlur;
        public bool pixel360;
        public int resolutionIndex;
        public int textureMipmapLimit;
        public int frameLimitIndex;
        public int antialiasing;
        public int shadowResolutionIndex;
        public int anisotropicFiltering;
        public int difficulty;
        public int vfxQuality, cameraShake, screenEffects;
    }

    readonly List<Resolution> resolutions = new();
    readonly Dictionary<Light, LightShadows> originalLightShadows = new();
    readonly Dictionary<string, OptionControl> controlsByKey = new();
    Settings saved;
    Settings draft;
    Settings factoryDefaults;
    Key[] savedKeys;
    Key[] draftKeys;
    ThirdPersonPlayerController player;
    NailongHealth bossHealth;
    NailongAI bossAI;
    SahurAttack playerAttack;
    float baseBossHealth;
    float baseBossSpeed;
    float basePlayerDamage;
    int section;
    bool showingSettings;
    bool confirmQuit;
    bool quitToMainMenu;
    Button saveGameButton, mainMenuButton;
    string pendingKey;
    float previousTimeScale = 1f;
    RenderPipelineAsset originalPipelineAsset;
    UniversalRenderPipelineAsset runtimePipelineAsset;

    void Awake()
    {
        // Legacy prefabs may still contain the former language selector.
        foreach (var row in GetComponentsInChildren<RectTransform>(true))
        {
            if (row.name != "language row" || !row.gameObject.activeSelf) continue;
            var content = (RectTransform)row.parent;
            float next = float.NegativeInfinity;
            foreach (RectTransform sibling in content)
                if (sibling.anchoredPosition.y < row.anchoredPosition.y)
                    next = Mathf.Max(next, sibling.anchoredPosition.y);
            if (!float.IsNegativeInfinity(next))
            {
                float gap = row.anchoredPosition.y - next;
                foreach (RectTransform sibling in content)
                    if (sibling.anchoredPosition.y <= next) sibling.anchoredPosition += Vector2.up * gap;
                content.sizeDelta -= Vector2.up * gap;
            }
            row.gameObject.SetActive(false);
        }
        options.RemoveAll(option => option.key == "language");
        EnsurePixel360Option();
        EnsureVfxOptions();
        Mavis.VisualStyles.VisualStyleUIController.InstallGraphicsRow(this);
        LocalizedGameText.BindTree(transform);
        player = FindFirstObjectByType<ThirdPersonPlayerController>();
        PopulateResolutions();
        foreach (Light light in FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            originalLightShadows[light] = light.shadows;
            lightShadowStates.Add(new LightShadowState { light = light, shadows = light.shadows });
        }
        CacheControls();
        CacheDifficultyTargets();
        ConfigureScrollHitAreas();
        factoryDefaults = CaptureDefaults();
        InitializeRuntimePipeline();
        saved = ReadSettings();
        draft = saved;
        savedKeys = ReadKeys();
        draftKeys = (Key[])savedKeys.Clone();
        BindRuntimeControls();
        MinimalMenuLayout.Settings(this);
        InstallSessionActions();
        ApplySettings(saved);
        Refresh();
        HideImmediate();
    }

    void PopulateResolutions()
    {
        foreach (Resolution resolution in Screen.resolutions)
            if (!resolutions.Exists(r => r.width == resolution.width && r.height == resolution.height))
                resolutions.Add(resolution);
        if (!resolutions.Exists(r => r.width == Screen.width && r.height == Screen.height))
            resolutions.Add(new Resolution { width = Screen.width, height = Screen.height });
    }

    void CacheControls()
    {
        controlsByKey.Clear();
        foreach (OptionControl option in options)
        {
            if (option.key == "shadowDistance" && option.slider != null) option.slider.maxValue = 800f;
            if (option.key == "cameraDistance" && option.slider != null)
            {
                option.slider.minValue = ThirdPersonPlayerController.MinimumCameraDistance;
                option.slider.maxValue = ThirdPersonPlayerController.MaximumCameraDistance;
            }
            controlsByKey[option.key] = option;
        }
    }

    void BindRuntimeControls()
    {
        if (bindingsReady) return;
        Bind();
        GameLocalization.Changed -= Refresh;
        GameLocalization.Changed += Refresh;
        Mavis.VisualStyles.VisualStyleManager.Changed -= Refresh;
        Mavis.VisualStyles.VisualStyleManager.Changed += Refresh;
        bindingsReady = true;
    }

    void OnEnable()
    {
        if (bindingsReady) return;
        // Native controls survive reload; managed caches and listeners do not.
        PopulateResolutions();
        CacheControls();
        foreach (var state in lightShadowStates)
            if (state.light) originalLightShadows[state.light] = state.shadows;
        BindRuntimeControls();
        Refresh();
    }

    void OnDisable() { if (active == this) Resume(); }

    void Bind()
    {
        foreach(var button in new[]{resumeButton,settingsButton,quitButton,backButton,applyButton,defaultsButton})
            GameUITheme.StyleButton(button, button == applyButton);
        resumeButton.onClick.AddListener(Resume);
        settingsButton.onClick.AddListener(ShowSettings);
        quitButton.onClick.AddListener(QuitOrConfirm);
        backButton.onClick.AddListener(BackFromSettings);
        applyButton.onClick.AddListener(ApplyDraft);
        defaultsButton.onClick.AddListener(RestoreDefaults);
        for (int i = 0; i < sectionTabs.Length; i++)
        {
            int index = i;
            sectionTabs[i].onClick.AddListener(() => SetSection(index));
        }
        foreach (OptionControl option in options)
        {
            string key = option.key;
            if (option.button != null)
            {
                GameUITheme.StyleButton(option.button);
                option.button.onClick.AddListener(() => ActivateOption(key));
            }
            if (option.slider != null) option.slider.onValueChanged.AddListener(value => SetSlider(key, value));
        }
    }

    void EnsurePixel360Option()
    {
        if (options.Exists(o => o.key == "pixel360")) return;
        var template = options.Find(o => o.key == "antialiasing");
        if (template?.button == null) return;
        var source = template.button.transform.parent.parent as RectTransform;
        var content = source.parent as RectTransform;
        var row = Instantiate(source.gameObject, content, false).GetComponent<RectTransform>();
        row.name = "PIXEL STYLE row";
        foreach (RectTransform existing in content)
            if (existing != row) existing.anchoredPosition += Vector2.down * 76f;
        row.SetAsFirstSibling(); row.anchoredPosition = new Vector2(0, -36);
        content.sizeDelta += Vector2.up * 76f;
        row.Find("Label").GetComponent<TextMeshProUGUI>().text = "PIXEL STYLE";
        row.Find("Explanation").GetComponent<TextMeshProUGUI>().text = "Ultra-light rendering with bold pixels; text stays sharp";
        var button = row.GetComponentInChildren<Button>(true);
        button.onClick = new Button.ButtonClickedEvent();
        options.Add(new OptionControl { key = "pixel360", button = button, value = button.GetComponentInChildren<TextMeshProUGUI>(true) });
    }

    void EnsureVfxOptions()
    {
        AddFeedbackOption("vfxQuality", "VFX QUALITY", "Low / Medium / High; combat cues stay visible", "antialiasing");
        AddFeedbackOption("cameraShake", "CAMERA SHAKE", "Off / Reduced / Full impact camera motion", "difficulty");
        AddFeedbackOption("screenEffects", "INTENSE FEEDBACK", "Off / Reduced / Full heat distortion and impact light", "difficulty");
    }

    void AddFeedbackOption(string key,string label,string explanation,string templateKey)
    {
        if(options.Exists(o=>o.key==key))return;
        var template=options.Find(o=>o.key==templateKey);
        if(template?.button==null)return;
        var source=template.button.transform.parent.parent as RectTransform;
        var content=source.parent as RectTransform;
        var row=Instantiate(source.gameObject,content,false).GetComponent<RectTransform>();
        row.name=key+" row";
        foreach(RectTransform existing in content)if(existing!=row)existing.anchoredPosition+=Vector2.down*76f;
        row.SetAsFirstSibling();row.anchoredPosition=new Vector2(0,-36);content.sizeDelta+=Vector2.up*76f;
        row.Find("Label").GetComponent<TextMeshProUGUI>().text=label;
        row.Find("Explanation").GetComponent<TextMeshProUGUI>().text=explanation;
        var button=row.GetComponentInChildren<Button>(true);button.onClick=new Button.ButtonClickedEvent();
        options.Add(new OptionControl{key=key,button=button,value=button.GetComponentInChildren<TextMeshProUGUI>(true)});
    }

    void ConfigureScrollHitAreas()
    {
        // Labels deliberately do not consume UI events. A transparent viewport
        // still needs a Graphic so scrolling/dragging empty space reaches ScrollRect.
        foreach (var scroll in GetComponentsInChildren<ScrollRect>(true))
        {
            if (!scroll.viewport) continue;
            var hitArea = scroll.viewport.GetComponent<Image>();
            if (!hitArea) hitArea = scroll.viewport.gameObject.AddComponent<Image>();
            hitArea.color = Color.clear;
            hitArea.raycastTarget = true;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 40f;
            scroll.movementType = ScrollRect.MovementType.Clamped;
        }
    }

    void Update()
    {
        if (SaveSlotMenu.BlocksInput) return;
        if (consumedFrame == Time.frameCount || (IsOpen && active != this)) return;
        if (Mavis.VisualStyles.VisualStyleUIController.BlocksParentInput || SahurLoadoutUI.BlocksInput || SugarfordTrade.BlocksInput) return;
        if (pendingKey != null)
        {
            if (GameControls.Down(GameControls.Command.Cancel))
            {
                pendingKey = null;
                Refresh();
                return;
            }
            if(Keyboard.current==null)return;
            foreach (KeyControl control in Keyboard.current.allKeys)
            {
                if (!control.wasPressedThisFrame) continue;
                AssignKey(pendingKey, control.keyCode);
                pendingKey = null;
                Refresh();
                return;
            }
            return;
        }
        if (!GameControls.Down(GameControls.Command.Pause)&&!(IsOpen&&GameControls.Down(GameControls.Command.Cancel))) return;
        consumedFrame = Time.frameCount;
        if (!IsOpen)
        {
            if (!mainMenuSettingsOnly) Open();
        }
        else if (showingSettings) BackFromSettings();
        else Resume();
    }

    public void OpenSettingsFromMainMenu()
    {
        if (!mainMenuSettingsOnly) return;
        Open();
        ShowSettings();
    }

    public void Open()
    {
        if (IsOpen || !isActiveAndEnabled) return;
        GameControls.ConsumeMenuInput();
        active = this;
        IsOpen = true;
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        saved = ReadSettings();
        draft = saved;
        savedKeys = ReadKeys();
        draftKeys = (Key[])savedKeys.Clone();
        confirmQuit = false;
        overlay.alpha = 1f;
        overlay.blocksRaycasts = true;
        overlay.interactable = true;
        ShowHome();
    }

    public void Resume()
    {
        if (active != this) return;
        GameControls.ConsumeMenuInput();
        pendingKey = null;
        draft = saved;
        IsOpen = false;
        active = null;
        Time.timeScale = previousTimeScale;
        Cursor.lockState = mainMenuSettingsOnly ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = mainMenuSettingsOnly;
        HideImmediate();
    }

    void BackFromSettings()
    {
        if (mainMenuSettingsOnly) Resume();
        else ShowHome();
    }

    void HideImmediate()
    {
        overlay.alpha = 0f;
        overlay.blocksRaycasts = false;
        overlay.interactable = false;
        homePanel.SetActive(false);
        settingsPanel.SetActive(false);
    }

    void ShowHome()
    {
        pendingKey = null;
        showingSettings = false;
        confirmQuit = false;
        quitLabel.text = "QUIT TO DESKTOP";
        if (mainMenuButton) mainMenuButton.GetComponentInChildren<TMP_Text>().text = "QUIT TO MAIN MENU";
        if (saveGameButton) saveGameButton.interactable = GameSaveManager.HasSavableGame;
        homePanel.SetActive(true);
        settingsPanel.SetActive(false);
        footerHint.text = "ESC  RESUME";
    }

    void ShowSettings()
    {
        showingSettings = true;
        homePanel.SetActive(false);
        settingsPanel.SetActive(true);
        SetSection(section);
        Refresh();
    }

    void SetSection(int next)
    {
        section = Mathf.Clamp(next, 0, SectionNames.Length - 1);
        for (int i = 0; i < sectionPanels.Length; i++)
        {
            bool selected = i == section;
            sectionPanels[i].SetActive(selected);
            GameUITheme.StyleButton(sectionTabs[i],selected);
            sectionTabLabels[i].color = selected ? Color.black : Color.white;
        }
        sectionTitle.text = SectionNames[section];
        footerHint.text = "ESC  BACK     /     APPLY TO SAVE";
    }

    void InstallSessionActions()
    {
        if (mainMenuSettingsOnly) return;
        Button CopyAction(string name, string caption, UnityEngine.Events.UnityAction action)
        {
            var frame = Instantiate(quitButton.transform.parent.gameObject, homePanel.transform);
            frame.name = name;
            var button = frame.GetComponentInChildren<Button>();
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(action);
            button.GetComponentInChildren<TMP_Text>().text = caption;
            return button;
        }
        saveGameButton = CopyAction("Save Game", "SAVE GAME", () =>
            SaveSlotMenu.Show(SaveSlotMenu.Mode.Save, slot =>
            {
                bool savedGame = GameSaveManager.SaveCurrentGame(slot);
                footerHint.text = savedGame ? "SAVED TO SLOT " + slot : "SAVE FAILED";
                return savedGame;
            }));
        mainMenuButton = CopyAction("Quit to Main Menu", "QUIT TO MAIN MENU", () => RequestQuit(true));
        var panel = (RectTransform)homePanel.transform;
        panel.sizeDelta = new Vector2(Mathf.Max(640, panel.sizeDelta.x), 740);
        var title = homePanel.transform.Find("Paused title") as RectTransform;
        if (title) title.anchoredPosition = new Vector2(0, 282);
        int row = 0;
        foreach (var button in new[] { resumeButton, settingsButton, saveGameButton, mainMenuButton, quitButton })
            ((RectTransform)button.transform.parent).anchoredPosition = new Vector2(0, 164 - row++ * 78);
    }

    void QuitOrConfirm() => RequestQuit(false);

    void RequestQuit(bool mainMenu)
    {
        if (SceneLoadingScreen.IsLoading) return;
        if (mainMenu && !Application.CanStreamedLevelBeLoaded("Assets/Scenes/Main Menu/MainMenu.unity"))
        {
            footerHint.text = "MAIN MENU IS UNAVAILABLE";
            return;
        }
        if (!confirmQuit || quitToMainMenu != mainMenu)
        {
            confirmQuit = true;
            quitToMainMenu = mainMenu;
            quitLabel.text = "QUIT TO DESKTOP";
            if (mainMenuButton) mainMenuButton.GetComponentInChildren<TMP_Text>().text = "QUIT TO MAIN MENU";
            (mainMenu ? mainMenuButton.GetComponentInChildren<TMP_Text>() : quitLabel).text = "CONFIRM EXIT";
            footerHint.text = GameSaveManager.HasSavableGame ?
                "CURRENT PROGRESS WILL BE SAVED  /  SELECT AGAIN TO EXIT" :
                "UNSAVED PROGRESS WILL BE LOST  /  SELECT AGAIN TO EXIT";
            return;
        }
        bool hasActiveGame = GameSaveManager.HasSavableGame;
        bool savedGame = GameSaveManager.SaveCurrentGame();
        if (hasActiveGame && !savedGame)
        {
            confirmQuit = false;
            quitLabel.text = "QUIT TO DESKTOP";
            if (mainMenuButton) mainMenuButton.GetComponentInChildren<TMP_Text>().text = "QUIT TO MAIN MENU";
            footerHint.text = "SAVE FAILED  /  EXIT CANCELLED";
            return;
        }
        PlayerPrefs.Save();
        if (mainMenu)
        {
            GameSaveManager.CancelPendingContinue();
            Resume();
            Time.timeScale = 1;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneLoadingScreen.Load("Assets/Scenes/Main Menu/MainMenu.unity");
            return;
        }
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void ActivateOption(string key)
    {
        if (key.StartsWith("key.", StringComparison.Ordinal))
        {
            pendingKey = key;
            controlsByKey[key].value.text = "PRESS A KEY...";
            footerHint.text = "PRESS A KEY  /  ESC TO CANCEL";
            return;
        }
        switch (key)
        {
            case "language":
                GameLocalization.SetLanguage(GameLanguage.English);
                break;
            case "vfxQuality": draft.vfxQuality=(draft.vfxQuality+1)%3; break;
            case "cameraShake": draft.cameraShake=(draft.cameraShake+1)%3; break;
            case "screenEffects": draft.screenEffects=(draft.screenEffects+1)%3; break;
            case "difficulty": draft.difficulty = (draft.difficulty + 1) % 3; break;
            case "invertY": draft.invertY = !draft.invertY; break;
            case "resolution": draft.resolutionIndex = (draft.resolutionIndex + 1) % resolutions.Count; break;
            case "fullscreen": draft.fullscreen = !draft.fullscreen; break;
            case "vsync": draft.vsync = !draft.vsync; break;
            case "frameLimit": draft.frameLimitIndex = (draft.frameLimitIndex + 1) % FrameLimits.Length; break;
            case "texture": draft.textureMipmapLimit = (draft.textureMipmapLimit + 1) % 3; break;
            case "antialiasing": draft.antialiasing = (draft.antialiasing + 1) % 3; break;
            case "pixel360": draft.pixel360 = !draft.pixel360; break;
            case "visualStyle": Mavis.VisualStyles.VisualStyleUIController.Open(transform); break;
            case "postProcessing": draft.postProcessing = !draft.postProcessing; break;
            case "shadows": draft.shadows = !draft.shadows; break;
            case "shadowResolution": draft.shadowResolutionIndex = (draft.shadowResolutionIndex + 1) % ShadowResolutions.Length; break;
            case "anisotropic": draft.anisotropicFiltering = (draft.anisotropicFiltering + 1) % 3; break;
            case "bloom": draft.bloom = !draft.bloom; break;
            case "vignette": draft.vignette = !draft.vignette; break;
            case "motionBlur": draft.motionBlur = !draft.motionBlur; break;
        }
        Refresh();
    }

    void SetSlider(string key, float value)
    {
        switch (key)
        {
            case "masterVolume": draft.masterVolume = value; break;
            case "sensitivity": draft.sensitivity = value; break;
            case "fieldOfView": draft.fieldOfView = value; break;
            case "cameraDistance": draft.cameraDistance = value; break;
            case "renderScale": draft.renderScale = value; break;
            case "shadowDistance": draft.shadowDistance = value; break;
            case "lodBias": draft.lodBias = value; break;
        }
        Refresh();
    }

    void AssignKey(string key, Key pressed)
    {
        if (!Enum.TryParse(key.Substring(4), out GameInputSettings.Action action)) return;
        if (pressed == Key.None || pressed == Key.Escape) return;
        int target = (int)action;
        for (int i = 0; i < draftKeys.Length; i++)
        {
            if (i == target || draftKeys[i] != pressed) continue;
            draftKeys[i] = draftKeys[target];
            break;
        }
        draftKeys[target] = pressed;
    }

    void ApplyDraft()
    {
        saved = draft;
        savedKeys = (Key[])draftKeys.Clone();
        ApplySettings(saved);
        for (int i = 0; i < savedKeys.Length; i++)
            GameInputSettings.Set((GameInputSettings.Action)i, savedKeys[i]);

        SavePreferences(saved);
        PlayerPrefs.Save();
        footerHint.text = "SETTINGS SAVED";
        Refresh();
    }

    void SavePreferences(Settings s)
    {
        PlayerPrefs.SetFloat(Prefix + "MasterVolume", s.masterVolume);
        PlayerPrefs.SetFloat(Prefix + "Sensitivity", s.sensitivity);
        PlayerPrefs.SetFloat(Prefix + "FieldOfView", s.fieldOfView);
        PlayerPrefs.SetFloat(Prefix + "CameraDistance", s.cameraDistance);
        Put("InvertY", s.invertY);
        Put("Fullscreen", s.fullscreen);
        Put("VSync", s.vsync);
        PlayerPrefs.SetInt(Prefix + "ResolutionWidth", resolutions[s.resolutionIndex].width);
        PlayerPrefs.SetInt(Prefix + "ResolutionHeight", resolutions[s.resolutionIndex].height);
        PlayerPrefs.SetInt(Prefix + "FrameLimit", FrameLimits[s.frameLimitIndex]);
        SaveGraphicsPreferences(s);
        PlayerPrefs.SetInt(Prefix + "Difficulty", s.difficulty);
        PlayerPrefs.SetInt(Prefix+"CameraShake",s.cameraShake);
        PlayerPrefs.SetInt(Prefix+"ScreenEffects",s.screenEffects);
    }

    void RestoreDefaults()
    {
        GameLocalization.SetLanguage(GameLanguage.English);
        draft = factoryDefaults;
        draftKeys = new Key[Enum.GetValues(typeof(GameInputSettings.Action)).Length];
        for (int i = 0; i < draftKeys.Length; i++)
            draftKeys[i] = GameInputSettings.Default((GameInputSettings.Action)i);
        Refresh();
        footerHint.text = "DEFAULTS READY  /  APPLY TO SAVE";
    }

    Settings CaptureDefaults()
    {
        return new Settings
        {
            masterVolume = 1f,
            sensitivity = 0.12f,
            fieldOfView = Camera.main != null ? Camera.main.fieldOfView : 60f,
            cameraDistance = ThirdPersonPlayerController.DefaultCameraDistance,
            // Spend the rendering budget on distant scenery. UI stays native;
            // lower pixel/texture/shadow costs while retaining FXAA and color grading.
            renderScale = 0.75f,
            shadowDistance = 60f,
            lodBias = 1.5f,
            invertY = false,
            fullscreen = Screen.fullScreen,
            // VSync overrides targetFrameRate on desktop; use the 60 FPS cap by default.
            vsync = false,
            postProcessing = true,
            shadows = true,
            bloom = false,
            vignette = false,
            motionBlur = false,
            resolutionIndex = FindResolution(Screen.width, Screen.height),
            textureMipmapLimit = 2,
            frameLimitIndex = 1,
            antialiasing = (int)AntialiasingMode.FastApproximateAntialiasing,
            shadowResolutionIndex = 0,
            anisotropicFiltering = (int)AnisotropicFiltering.Enable,
            difficulty = 1,
            vfxQuality = 2, cameraShake = 2, screenEffects = 2
        };
    }

    Settings ReadSettings()
    {
        // Read existing preferences before first-run initialization so older installs
        // retain custom settings even when they have no initialization marker yet.
        Settings s = factoryDefaults;
        s.masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "MasterVolume", s.masterVolume));
        s.sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "Sensitivity", s.sensitivity), 0.03f, 0.5f);
        s.fieldOfView = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "FieldOfView", s.fieldOfView), 50f, 90f);
        s.cameraDistance = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "CameraDistance", s.cameraDistance), ThirdPersonPlayerController.MinimumCameraDistance, ThirdPersonPlayerController.MaximumCameraDistance);
        if (PlayerPrefs.GetInt(Prefix + "CameraDistanceV2", 0) == 0)
        {
            // The old slider stopped at 11 m. A saved value on that cap was as far back as the camera could sit.
            if (s.cameraDistance >= 10.95f) s.cameraDistance = ThirdPersonPlayerController.DefaultCameraDistance;
            PlayerPrefs.SetFloat(Prefix + "CameraDistance", s.cameraDistance);
            PlayerPrefs.SetInt(Prefix + "CameraDistanceV2", 1);
        }
        s.renderScale = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "RenderScale", s.renderScale), 0.6f, 1.2f);
        s.shadowDistance = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "ShadowDistance", s.shadowDistance), 15f, 800f);
        s.lodBias = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "LodBias", s.lodBias), 0.5f, 3f);
        s.invertY = Get("InvertY", s.invertY);
        s.fullscreen = Get("Fullscreen", s.fullscreen);
        s.vsync = Get("VSync", s.vsync);
        s.postProcessing = Get("PostProcessing", s.postProcessing);
        s.shadows = Get("Shadows", s.shadows);
        s.bloom = Get("Bloom", s.bloom);
        s.vignette = Get("Vignette", s.vignette);
        s.motionBlur = Get("MotionBlur", s.motionBlur);
        s.pixel360 = Get("Pixel360", false);
        s.resolutionIndex = FindResolution(
            PlayerPrefs.GetInt(Prefix + "ResolutionWidth", resolutions[s.resolutionIndex].width),
            PlayerPrefs.GetInt(Prefix + "ResolutionHeight", resolutions[s.resolutionIndex].height));
        s.textureMipmapLimit = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "TextureMipmapLimit", s.textureMipmapLimit), 0, 2);
        s.frameLimitIndex = Array.IndexOf(FrameLimits, PlayerPrefs.GetInt(Prefix + "FrameLimit", 60));
        if (s.frameLimitIndex < 0) s.frameLimitIndex = 1;
        s.antialiasing = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "Antialiasing", s.antialiasing), 0, 2);
        s.shadowResolutionIndex = Array.IndexOf(ShadowResolutions,
            PlayerPrefs.GetInt(Prefix + "ShadowResolution", ShadowResolutions[s.shadowResolutionIndex]));
        if (s.shadowResolutionIndex < 0) s.shadowResolutionIndex = factoryDefaults.shadowResolutionIndex;
        s.anisotropicFiltering = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "AnisotropicFiltering", s.anisotropicFiltering), 0, 2);
        s.vfxQuality = Mathf.Clamp(PlayerPrefs.GetInt(Prefix+"VfxQuality",2),0,2);
        s.cameraShake = Mathf.Clamp(PlayerPrefs.GetInt(Prefix+"CameraShake",2),0,2);
        s.screenEffects = Mathf.Clamp(PlayerPrefs.GetInt(Prefix+"ScreenEffects",2),0,2);
        s.difficulty = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "Difficulty", 1), 0, 2);
        if (PlayerPrefs.GetInt(RecommendedDefaultsKey, 0) == 0)
        {
            // Awake applies this resolved configuration immediately, before the menu is opened.
            SavePreferences(s);
            PlayerPrefs.SetInt(RecommendedDefaultsKey, 1);
            PlayerPrefs.Save();
        }
        return s;
    }

    static void SaveGraphicsPreferences(Settings s)
    {
        PlayerPrefs.SetInt(Prefix+"VfxQuality",s.vfxQuality);
        PlayerPrefs.SetFloat(Prefix + "RenderScale", s.renderScale);
        PlayerPrefs.SetFloat(Prefix + "ShadowDistance", s.shadowDistance);
        PlayerPrefs.SetFloat(Prefix + "LodBias", s.lodBias);
        PlayerPrefs.SetInt(Prefix + "TextureMipmapLimit", s.textureMipmapLimit);
        PlayerPrefs.SetInt(Prefix + "Antialiasing", s.antialiasing);
        PlayerPrefs.SetInt(Prefix + "ShadowResolution", ShadowResolutions[s.shadowResolutionIndex]);
        PlayerPrefs.SetInt(Prefix + "AnisotropicFiltering", s.anisotropicFiltering);
        Put("PostProcessing", s.postProcessing);
        Put("Shadows", s.shadows);
        Put("Bloom", s.bloom);
        Put("Vignette", s.vignette);
        Put("MotionBlur", s.motionBlur);
        Put("Pixel360", s.pixel360);
    }

    static void Put(string name, bool value) => PlayerPrefs.SetInt(Prefix + name, value ? 1 : 0);
    static bool Get(string name, bool fallback) => PlayerPrefs.GetInt(Prefix + name, fallback ? 1 : 0) != 0;

    static bool EffectActive<T>(bool fallback) where T : VolumeComponent
    {
        foreach (Volume volume in FindObjectsByType<Volume>(FindObjectsSortMode.None))
            if (volume.sharedProfile != null && volume.sharedProfile.TryGet(out T effect))
                return effect.active;
        return fallback;
    }

    void InitializeRuntimePipeline()
    {
        originalPipelineAsset = QualitySettings.renderPipeline;
        if (GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset active) return;
        runtimePipelineAsset = Instantiate(active);
        runtimePipelineAsset.name = active.name + " (Runtime Settings)";
        runtimePipelineAsset.hideFlags = HideFlags.DontSave;
        QualitySettings.renderPipeline = runtimePipelineAsset;
    }

    Key[] ReadKeys()
    {
        var keys = new Key[Enum.GetValues(typeof(GameInputSettings.Action)).Length];
        for (int i = 0; i < keys.Length; i++)
            keys[i] = GameInputSettings.Get((GameInputSettings.Action)i);
        return keys;
    }

    int FindResolution(int width, int height)
    {
        for (int i = 0; i < resolutions.Count; i++)
            if (resolutions[i].width == width && resolutions[i].height == height) return i;
        return resolutions.Count - 1;
    }

    void CacheDifficultyTargets()
    {
        if (bossHealth == null)
        {
            bossHealth = FindFirstObjectByType<NailongHealth>();
            if (bossHealth != null) baseBossHealth = bossHealth.maxHealth;
        }
        if (bossAI == null)
        {
            bossAI = FindFirstObjectByType<NailongAI>();
            if (bossAI != null) baseBossSpeed = bossAI.chaseSpeed;
        }
        if (playerAttack == null)
        {
            playerAttack = FindFirstObjectByType<SahurAttack>();
            if (playerAttack != null) basePlayerDamage = playerAttack.damage;
        }
    }

    void ApplySettings(Settings s)
    {
        CombatVfxSettings.Apply(s.vfxQuality,s.cameraShake,s.screenEffects);
        Pixel360Rendering.ReleaseCurrent();
        GameAudioPolicy.ApplyMasterVolume(s.masterVolume);
        var camera = Camera.main;
        // The title scene's presentation camera is not tagged MainCamera.
        if (camera == null && mainMenuSettingsOnly) camera = FindFirstObjectByType<Camera>();
        if (camera != null)
        {
            camera.fieldOfView = s.fieldOfView;
            var urp = camera.GetUniversalAdditionalCameraData();
            if (urp != null)
            {
                urp.antialiasing = (AntialiasingMode)s.antialiasing;
                urp.renderPostProcessing = s.postProcessing;
            }
        }
        if (player == null) player = FindFirstObjectByType<ThirdPersonPlayerController>();
        if (player != null)
        {
            player.mouseSensitivity = s.sensitivity;
            player.invertLookY = s.invertY;
            player.cameraCollision = true;
            player.cameraDistance = s.cameraDistance;
        }
        QualitySettings.globalTextureMipmapLimit = s.textureMipmapLimit;
        QualitySettings.anisotropicFiltering = (AnisotropicFiltering)s.anisotropicFiltering;
        QualitySettings.lodBias = s.lodBias;
        QualitySettings.vSyncCount = s.vsync ? 1 : 0;
        Application.targetFrameRate = FrameLimits[s.frameLimitIndex];
        if (runtimePipelineAsset != null)
        {
            runtimePipelineAsset.renderScale = s.renderScale;
            runtimePipelineAsset.shadowDistance = s.shadowDistance;
            int shadowResolution = ShadowResolutions[s.shadowResolutionIndex];
            runtimePipelineAsset.mainLightShadowmapResolution = shadowResolution;
            runtimePipelineAsset.additionalLightsShadowmapResolution = shadowResolution;
        }
        foreach (var pair in originalLightShadows)
            if (pair.Key != null) pair.Key.shadows = s.shadows ? pair.Value : LightShadows.None;
        foreach (Volume volume in FindObjectsByType<Volume>(FindObjectsSortMode.None))
        {
            VolumeProfile profile = volume.profile;
            if (profile == null) continue;
            if (profile.TryGet(out Bloom bloom)) bloom.active = s.bloom;
            if (profile.TryGet(out Vignette vignette)) vignette.active = s.vignette;
            if (profile.TryGet(out MotionBlur motionBlur)) motionBlur.active = s.motionBlur;
        }
        CacheDifficultyTargets();
        float bossHealthFactor = s.difficulty == 0 ? 0.75f : s.difficulty == 2 ? 1.35f : 1f;
        float bossSpeedFactor = s.difficulty == 0 ? 0.85f : s.difficulty == 2 ? 1.2f : 1f;
        float playerDamageFactor = s.difficulty == 0 ? 1.2f : s.difficulty == 2 ? 0.85f : 1f;
        if (bossHealth != null)
        {
            float fraction = bossHealth.HealthFraction;
            bossHealth.maxHealth = baseBossHealth * bossHealthFactor;
            bossHealth.currentHealth = bossHealth.maxHealth * fraction;
        }
        if (bossAI != null) bossAI.chaseSpeed = baseBossSpeed * bossSpeedFactor;
        if (playerAttack != null) playerAttack.damage = basePlayerDamage * playerDamageFactor;
        Resolution resolution = resolutions[s.resolutionIndex];
        FullScreenMode mode = s.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        if (Screen.width != resolution.width || Screen.height != resolution.height || Screen.fullScreenMode != mode)
            Screen.SetResolution(resolution.width, resolution.height, mode);
        Pixel360Rendering.Configure(runtimePipelineAsset, s.pixel360);
    }

    void Refresh()
    {
        foreach (OptionControl option in options)
        {
            string value = ValueText(option.key);
            if (option.value != null) option.value.text = option.key == pendingKey ? "PRESS A KEY..." : value;
            if (option.key == "antialiasing" || option.key == "motionBlur" || option.key == "renderScale")
            {
                if (option.button) option.button.interactable = !draft.pixel360;
                if (option.slider) option.slider.interactable = !draft.pixel360;
            }
            if (option.slider == null) continue;
            float current = option.key switch
            {
                "masterVolume" => draft.masterVolume,
                "sensitivity" => draft.sensitivity,
                "fieldOfView" => draft.fieldOfView,
                "cameraDistance" => draft.cameraDistance,
                "renderScale" => draft.renderScale,
                "shadowDistance" => draft.shadowDistance,
                "lodBias" => draft.lodBias,
                _ => 0f
            };
            option.slider.SetValueWithoutNotify(current);
        }
    }

    string ValueText(string key)
    {
        if (key == "language") return GameLocalization.Language == GameLanguage.English ? "English" : "English";
        if (key.StartsWith("key.", StringComparison.Ordinal) &&
            Enum.TryParse(key.Substring(4), out GameInputSettings.Action action))
            return draftKeys[(int)action].ToString().ToUpperInvariant();
        switch (key)
        {
            case "vfxQuality": return new[]{"LOW","MEDIUM","HIGH"}[draft.vfxQuality];
            case "cameraShake": return new[]{"OFF","REDUCED","FULL"}[draft.cameraShake];
            case "screenEffects": return new[]{"OFF","REDUCED","FULL"}[draft.screenEffects];
            case "difficulty": return new[] { "EASY", "NORMAL", "HARD" }[draft.difficulty];
            case "cameraDistance": return WorldMeasurements.ToMetres(draft.cameraDistance).ToString("0.0") + " M";
            case "masterVolume": return Mathf.RoundToInt(draft.masterVolume * 100f) + "%";
            case "sensitivity": return draft.sensitivity.ToString("0.00");
            case "fieldOfView": return Mathf.RoundToInt(draft.fieldOfView) + "°";
            case "invertY": return OnOff(draft.invertY);
            case "resolution":
                var r = resolutions[draft.resolutionIndex];
                return r.width + " × " + r.height;
            case "fullscreen": return draft.fullscreen ? "BORDERLESS" : "WINDOWED";
            case "vsync": return OnOff(draft.vsync);
            case "frameLimit": return FrameLimits[draft.frameLimitIndex] < 0 ? "UNLIMITED" : FrameLimits[draft.frameLimitIndex] + " FPS";
            case "texture": return new[] { "FULL", "HALF", "QUARTER" }[draft.textureMipmapLimit];
            case "antialiasing": return draft.pixel360 ? "OFF / PIXEL" : new[] { "OFF", "FXAA", "SMAA" }[draft.antialiasing];
            case "pixel360": return draft.pixel360 ? "ON / ULTRA LIGHT" : "OFF";
            case "visualStyle": return Mavis.VisualStyles.VisualStyleManager.Instance?.Current?.displayName ?? "Realistic";
            case "postProcessing": return OnOff(draft.postProcessing);
            case "shadows": return OnOff(draft.shadows);
            case "renderScale": return draft.pixel360 ? "PIXEL STYLE" : Mathf.RoundToInt(draft.renderScale * 100f) + "%";
            case "shadowDistance": return Mathf.RoundToInt(WorldMeasurements.ToMetres(draft.shadowDistance)) + " M";
            case "shadowResolution": return ShadowResolutions[draft.shadowResolutionIndex].ToString();
            case "anisotropic": return new[] { "OFF", "PER TEXTURE", "FORCED" }[draft.anisotropicFiltering];
            case "lodBias": return draft.lodBias.ToString("0.0") + "X";
            case "bloom": return OnOff(draft.bloom);
            case "vignette": return OnOff(draft.vignette);
            case "motionBlur": return draft.pixel360 ? "OFF / PIXEL" : OnOff(draft.motionBlur);
            default: return "";
        }
    }

    static string OnOff(bool enabled) => enabled ? "ON" : "OFF";

    void OnDestroy()
    {
        if (active == this) Resume();
        Pixel360Rendering.Release(runtimePipelineAsset);
        GameLocalization.Changed -= Refresh;
        Mavis.VisualStyles.VisualStyleManager.Changed -= Refresh;
        if (runtimePipelineAsset != null)
        {
            QualitySettings.renderPipeline = originalPipelineAsset;
            Destroy(runtimePipelineAsset);
        }

    }
}
