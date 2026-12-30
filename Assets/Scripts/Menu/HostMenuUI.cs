using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;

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


    void Start()
    {
        UpdateUI();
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

    public void CreateMatch()
    {
        MatchSettings.isHost = true;
        MatchSettings.totalSlots = totalSlots;
        MatchSettings.botCount = botCount;
        MatchSettings.roomPassword = passwordInput.text;

        SceneManager.LoadScene("Lobby");
    }

    public void Back()
    {
        SceneManager.LoadScene("MainMenu");
    }
}