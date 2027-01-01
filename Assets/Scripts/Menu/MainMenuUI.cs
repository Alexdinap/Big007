using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using System.Collections;
using System.Linq;
using TMPro;

public class MainMenuUI : MonoBehaviour
{
    // =========================
    // MAIN BUTTONS
    // =========================
    [Header("Main Buttons")]
    public Button HostButton;
    public Button JoinButton;
    public Button QuitButton;
    public Button SettingButton;
    public Button LanguageButton;
    public Button AccountButton;

    // =========================
    // LANGUAGE MENU
    // =========================
    [Header("Language Menu")]
    public GameObject LanguagePanel;
    public GameObject LanguageOverlay;

    // =========================
    // SETTINGS PANEL
    // =========================
    [Header("Settings Panel")]
    public GameObject SettingsPanel;
    public GameObject SettingsOverlay;

    // =========================
    // ACCOUNT PANEL
    // =========================
    [Header("Account Panel")]
    public GameObject AccountPanel;
    public GameObject AccountOverlay;

    [SerializeField] private TMP_InputField mainMenuNameInput;
    [SerializeField] private TMP_InputField settingsNameInput;


    // =========================
    // AUDIO SETTINGS
    // =========================
    [Header("Audio Settings")]
    public Slider masterVolumeSlider;
    public Slider musicVolumeSlider;
    public Slider sfxVolumeSlider;
    public Toggle musicToggle;
    public Toggle sfxToggle;

    // =========================
    // UI SETTINGS
    // =========================
    [Header("UI Settings")]
    public TMP_Dropdown textSizeDropdown;
    public Toggle showTimerToggle;
    public Toggle highContrastToggle;
    public Toggle vibrationToggle;

    // =========================
    // UNITY LIFECYCLE
    // =========================
        void Awake()
    {
        // Carica il nome salvato, se esiste
        PlayerProfile.PlayerName = PlayerPrefs.GetString("PlayerName", "");
    }

    void Start()
    {
        Screen.sleepTimeout = SleepTimeout.SystemSetting;
        if (mainMenuNameInput) mainMenuNameInput.characterLimit = 16;
        if (settingsNameInput) settingsNameInput.characterLimit = 16;

        // Panels
        if (LanguagePanel)   LanguagePanel.SetActive(false);
        if (LanguageOverlay) LanguageOverlay.SetActive(false);
        if (SettingsPanel)   SettingsPanel.SetActive(false);
        if (SettingsOverlay) SettingsOverlay.SetActive(false);
        if (AccountPanel)    AccountPanel.SetActive(false);
        if (AccountOverlay)  AccountOverlay.SetActive(false);

        LoadSettings();
        ApplyUISettings();
        RefreshPlayerNameFields();
    }

    // =========================
    // MAIN MENU
    // =========================
    #region MainMenu

    public void HostGame() => SceneManager.LoadScene("HostMenu");
    public void JoinGame() => SceneManager.LoadScene("JoinMenu");

    public void QuitGame()
    {
        #if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
        #else
                Application.Quit();
        #endif
    }

    public void OpenSettings() => ToggleSettings();
    public void OpenAccount()  => ToggleAccount();

    #endregion

    // =========================
    // SETTINGS PANEL
    // =========================
    #region SettingsPanel

    public void ToggleSettings()
    {
        bool open = SettingsPanel && !SettingsPanel.activeSelf;
        if (SettingsPanel)   SettingsPanel.SetActive(open);
        if (SettingsOverlay) SettingsOverlay.SetActive(open);
        if (open) RefreshPlayerNameFields();

    }

    public void CloseSettings()
    {
        if (SettingsPanel)   SettingsPanel.SetActive(false);
        if (SettingsOverlay) SettingsOverlay.SetActive(false);
    }

    #endregion

    // =========================
    // ACCOUNT PANEL
    // =========================
    #region AccountPanel

    public void ToggleAccount()
    {
        bool open = AccountPanel && !AccountPanel.activeSelf;
        if (AccountPanel)   AccountPanel.SetActive(open);
        if (AccountOverlay) AccountOverlay.SetActive(open);
        if (open) RefreshPlayerNameFields();
    }


    public void CloseAccount()
    {
        if (AccountPanel)   AccountPanel.SetActive(false);
        if (AccountOverlay) AccountOverlay.SetActive(false);
    }

    public void OnPlayerNameChanged(string value)
    {
        value = new string(value.Trim().Where(char.IsLetterOrDigit).Take(16).ToArray());

        if (string.IsNullOrEmpty(value))
            return;

        PlayerProfile.PlayerName = value;
        PlayerPrefs.SetString("PlayerName", value);
    }

    public void RefreshPlayerNameFields()
    {
        if (string.IsNullOrEmpty(PlayerProfile.PlayerName))
            return;

        if (mainMenuNameInput)
            mainMenuNameInput.SetTextWithoutNotify(PlayerProfile.PlayerName);

        if (settingsNameInput)
            settingsNameInput.SetTextWithoutNotify(PlayerProfile.PlayerName);
    }

    #endregion

    // =========================
    // LANGUAGE MENU
    // =========================
    #region Language

    public void ToggleLanguageMenu()
    {
        bool open = LanguagePanel && !LanguagePanel.activeSelf;
        if (LanguagePanel)   LanguagePanel.SetActive(open);
        if (LanguageOverlay) LanguageOverlay.SetActive(open);
    }

    public void CloseLanguageMenu()
    {
        if (LanguagePanel)   LanguagePanel.SetActive(false);
        if (LanguageOverlay) LanguageOverlay.SetActive(false);
    }

    public void SetEnglish()    => SetLanguage("en");
    public void SetItalian()    => SetLanguage("it");
    public void SetSpanish()    => SetLanguage("es");
    public void SetPortuguese() => SetLanguage("pt");
    public void SetGerman()     => SetLanguage("de");
    public void SetFrench()     => SetLanguage("fr");
    public void SetRussian()    => SetLanguage("ru");
    public void SetJapanese()   => SetLanguage("ja");
    public void SetChinese()    => SetLanguage("zh-Hans");
    public void SetArabic()     => SetLanguage("ar");

    void SetLanguage(string code)
    {
        PlayerPrefs.SetString("language", code);
        StartCoroutine(ApplyLanguage(code));
        CloseLanguageMenu();
    }

    IEnumerator ApplyLanguage(string code)
    {
        yield return LocalizationSettings.InitializationOperation;

        foreach (var locale in LocalizationSettings.AvailableLocales.Locales)
        {
            if (locale.Identifier.Code == code)
            {
                LocalizationSettings.SelectedLocale = locale;
                yield break;
            }
        }
    }

    #endregion

    // =========================
    // AUDIO SETTINGS
    // =========================
    #region Audio

    public void OnMasterVolumeChanged(float value)
    {
        PlayerPrefs.SetFloat("masterVolume", value);
    }

    public void OnMusicVolumeChanged(float value)
    {
        PlayerPrefs.SetFloat("musicVolume", value);
    }

    public void OnSfxVolumeChanged(float value)
    {
        PlayerPrefs.SetFloat("sfxVolume", value);
    }

    public void OnMusicToggle(bool enabled)
    {
        PlayerPrefs.SetInt("musicEnabled", enabled ? 1 : 0);
    }

    public void OnSfxToggle(bool enabled)
    {
        PlayerPrefs.SetInt("sfxEnabled", enabled ? 1 : 0);
    }

    #endregion

    // =========================
    // UI SETTINGS
    // =========================
    #region UISettings

    public void OnTextSizeChanged(int index)
    {
        PlayerPrefs.SetInt("textSize", index);
        ApplyUISettings();
    }

    public void OnShowTimerToggle(bool enabled)
    {
        PlayerPrefs.SetInt("showTimer", enabled ? 1 : 0);
    }

    public void OnHighContrastToggle(bool enabled)
    {
        PlayerPrefs.SetInt("highContrast", enabled ? 1 : 0);
    }

    void ApplyUISettings()
    {
        float scale = 1f;
        int index = PlayerPrefs.GetInt("textSize", 1);

        if (index == 0) scale = 0.85f;
        if (index == 2) scale = 1.15f;

        transform.localScale = Vector3.one * scale;
    }

    #endregion

    // =========================
    // LOAD / RESET SETTINGS
    // =========================
    #region LoadReset

    void LoadSettings()
    {
        if (masterVolumeSlider)
            masterVolumeSlider.value = PlayerPrefs.GetFloat("masterVolume", 80f);

        if (musicVolumeSlider)
            musicVolumeSlider.value = PlayerPrefs.GetFloat("musicVolume", 80f);

        if (sfxVolumeSlider)
            sfxVolumeSlider.value = PlayerPrefs.GetFloat("sfxVolume", 80f);

        if (musicToggle)
            musicToggle.isOn = PlayerPrefs.GetInt("musicEnabled", 1) == 1;

        if (sfxToggle)
            sfxToggle.isOn = PlayerPrefs.GetInt("sfxEnabled", 1) == 1;

        if (textSizeDropdown)
            textSizeDropdown.value = PlayerPrefs.GetInt("textSize", 1);

        if (showTimerToggle)
            showTimerToggle.isOn = PlayerPrefs.GetInt("showTimer", 1) == 1;

        if (highContrastToggle)
            highContrastToggle.isOn = PlayerPrefs.GetInt("highContrast", 0) == 1;
        
        if (vibrationToggle)
            vibrationToggle.isOn = PlayerPrefs.GetInt("vibration", 1) == 1;
    }

    public void ResetSettings()
    {
        PlayerPrefs.DeleteKey("masterVolume");
        PlayerPrefs.DeleteKey("musicVolume");
        PlayerPrefs.DeleteKey("sfxVolume");
        PlayerPrefs.DeleteKey("musicEnabled");
        PlayerPrefs.DeleteKey("sfxEnabled");
        PlayerPrefs.DeleteKey("textSize");
        PlayerPrefs.DeleteKey("showTimer");
        PlayerPrefs.DeleteKey("highContrast");
        PlayerPrefs.DeleteKey("vibration");

        LoadSettings();
        ApplyUISettings();
    }

    public void OnVibrationToggle(bool enabled)
    {
        PlayerPrefs.SetInt("vibration", enabled ? 1 : 0);
    }

    #endregion
}