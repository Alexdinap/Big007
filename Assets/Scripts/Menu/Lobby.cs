using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class Lobby : MonoBehaviour
{
    public Button StartButton;
    public Button QuitButton;
    public TMP_Text lobbyCodeLabel;
    public TMP_Text statusText;

    //nameInput.text = PlayerProfile.PlayerName;

    void Start()
    {
        if (lobbyCodeLabel)
            lobbyCodeLabel.text = RelayLobbyService.Instance != null
                ? RelayLobbyService.Instance.LobbyCode
                : MatchSettings.lobbyCode;

        bool isHost = MatchSettings.isHost;
        if (StartButton)
            StartButton.gameObject.SetActive(isHost);

        if (statusText)
            statusText.text = isHost ? "Host" : "Client";
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Quit();
    }

    public void StartMatch()
    {
        if (!MatchSettings.isHost)
            return;

        var session = NetworkSessionManager.Instance;
        if (session != null && session.NetworkManager != null &&
            session.NetworkManager.IsListening)
        {
            session.NetworkManager.SceneManager.LoadScene("Partita", LoadSceneMode.Single);
            return;
        }

        SceneManager.LoadScene("Partita");
    }

    public async void Quit()
    {
        if (RelayLobbyService.Instance != null)
            await RelayLobbyService.Instance.LeaveSessionAsync();
        else
        {
            var session = NetworkSessionManager.Instance;
            if (session != null)
                await session.ShutdownAsync();
        }

        SceneManager.LoadScene("MainMenu");
    }
}
