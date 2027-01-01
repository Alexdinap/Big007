using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class HostMenuUI : MonoBehaviour
{
    [Header("UI")]
    public TMP_Text totalPlayersLabel;
    public TMP_Text botCountLabel;
    public TMP_Text freeSlotsLabel;
    public TMP_InputField passwordInput;

    [Header("Config")]
    public int minPlayers = 3;
    public int maxPlayers = 15;

    public Button addBotButton;
    public Button removeBotButton;
    private int totalSlots = 4;
    private int botCount = 3;

    public TMP_Text sliderValueLabel;
    public Slider totalPlayersSlider;
    public TMP_Text livesValueLabel;
    public Slider livesSlider;
    public Toggle randomGunPassToggle;
    public TMP_Text randomGunPassLabel;
    public Toggle onlineModeToggle;
    public Toggle publicAmmoToggle;
    public TMP_Text statusText;


    void Start()
    {
        if (passwordInput) passwordInput.characterLimit = 32;
        if (totalPlayersSlider)
        {
            totalPlayersSlider.minValue = minPlayers;
            totalPlayersSlider.maxValue = 20;
        }

        if (livesSlider)
        {
            livesSlider.minValue = 1;
            livesSlider.maxValue = 5;
        }

        UpdateUI();
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Back();
    }

    // SLIDER → chiama questo metodo
    public void SetTotalPlayers(float value)
    {
        int v = Mathf.RoundToInt(value);

        totalSlots = v;

        sliderValueLabel.text = v.ToString();

        int maxBotsAllowed = totalSlots - 1;
        if (botCount > maxBotsAllowed)
            botCount = maxBotsAllowed;

        UpdateUI();
    }

    public void SetStartingLives(float value)
    {
        if (livesValueLabel)
            livesValueLabel.text = Mathf.RoundToInt(value).ToString();
    }

    public void SetRandomGunPass(bool value)
    {
        if (randomGunPassLabel)
            randomGunPassLabel.text = value ? "Passaggio pistola: casuale" : "Passaggio pistola: orario";
    }

    public void AddBot()
    {
        if (botCount < totalSlots - 1)
        {
            botCount++;
            UpdateUI();
        }
    }

    public void RemoveBot()
    {
        if (botCount > 0)
        {
            botCount--;
            UpdateUI();
        }
    }

    void UpdateUI()
    {
        totalPlayersLabel.text = $"Total Players: {totalSlots}";
        botCountLabel.text = $"Bots: {botCount}";
        freeSlotsLabel.text = $"Free player slots: {totalSlots - botCount - 1}";
        
        addBotButton.interactable = botCount < totalSlots - 1;
        removeBotButton.interactable = botCount > 0;
    }

    public async void CreateMatch()
    {
        MatchSettings.isHost = true;
        MatchSettings.totalSlots = totalSlots;
        MatchSettings.botCount = botCount;
        MatchSettings.roomPassword = passwordInput.text;
        MatchSettings.startingLives = livesSlider
            ? Mathf.RoundToInt(livesSlider.value)
            : 1;
        MatchSettings.randomGunPass = randomGunPassToggle
            ? randomGunPassToggle.isOn
            : false;
        MatchSettings.publicAmmo = publicAmmoToggle
            ? publicAmmoToggle.isOn
            : false;
        MatchSettings.networkMode = onlineModeToggle && onlineModeToggle.isOn
            ? MatchSettings.NetworkMode.Online
            : MatchSettings.NetworkMode.Lan;

        if (MatchSettings.networkMode == MatchSettings.NetworkMode.Lan)
        {
            var session = NetworkSessionManager.Instance;
            if (session == null)
                session = new GameObject("NetworkSessionManager").AddComponent<NetworkSessionManager>();

            if (!session.StartLanHost(7777))
            {
                if (statusText) statusText.text = "Impossibile avviare host LAN.";
                return;
            }

            MatchSettings.lobbyCode = string.Empty;
            SceneManager.LoadScene("Lobby");
            return;
        }

        RelayLobbyService lobbyService = RelayLobbyService.Instance;
        if (lobbyService == null)
        {
            lobbyService = new GameObject("RelayLobbyService").AddComponent<RelayLobbyService>();
        }

        if (!await lobbyService.CreateRelayHostAsync(totalSlots,
                string.IsNullOrWhiteSpace(PlayerProfile.PlayerName)
                    ? "Room"
                    : $"{PlayerProfile.PlayerName}'s Room",
                MatchSettings.roomPassword))
        {
            return;
        }

        MatchSettings.lobbyCode = lobbyService.LobbyCode;
        SceneManager.LoadScene("Lobby");
    }

    public void Back()
    {
        SceneManager.LoadScene("MainMenu");
    }
}