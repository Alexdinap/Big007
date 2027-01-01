using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class JoinMenuUI : MonoBehaviour
{
    public TMP_InputField lobbyCodeInput;
    public TMP_InputField passwordInput;
    public GameObject errorPopup;
    public TMP_Text errorText;
    public TMP_InputField addressInput;
    public TMP_InputField portInput;
    public Toggle onlineModeToggle;

    void Start()
    {
        if (errorPopup) errorPopup.SetActive(false);
        if (lobbyCodeInput) lobbyCodeInput.characterLimit = 12;
        if (passwordInput) passwordInput.characterLimit = 32;
        if (addressInput) addressInput.characterLimit = 64;
        if (portInput) portInput.characterLimit = 5;
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Back();
    }

    public async void JoinMatch()
    {
        if (onlineModeToggle && !onlineModeToggle.isOn)
        {
            string address = addressInput ? addressInput.text.Trim() : "127.0.0.1";
            if (string.IsNullOrWhiteSpace(address))
                address = "127.0.0.1";

            ushort port = 7777;
            if (portInput && !ushort.TryParse(portInput.text, out port))
            {
                ShowError("Porta LAN non valida.");
                return;
            }

            var session = NetworkSessionManager.Instance;
            if (session == null)
                session = new GameObject("NetworkSessionManager").AddComponent<NetworkSessionManager>();

            if (session.StartLanClient(address, port, passwordInput ? passwordInput.text : null))
            {
                MatchSettings.isHost = false;
                MatchSettings.botCount = 0;
                MatchSettings.networkMode = MatchSettings.NetworkMode.Lan;
                SceneManager.LoadScene("Lobby");
            }
            else
            {
                ShowError("Impossibile connettersi al server LAN.");
            }
            return;
        }

        string lobbyCode = lobbyCodeInput
            ? lobbyCodeInput.text.Trim()
            : MatchSettings.lobbyCode;
        string password = passwordInput ? passwordInput.text : null;

        if (string.IsNullOrWhiteSpace(lobbyCode))
        {
            ShowError("Inserisci il codice lobby.");
            return;
        }

        RelayLobbyService lobbyService = RelayLobbyService.Instance;
        if (lobbyService == null)
            lobbyService = new GameObject("RelayLobbyService").AddComponent<RelayLobbyService>();

        if (await lobbyService.JoinRelayLobbyAsync(lobbyCode, password))
        {
            MatchSettings.isHost = false;
            MatchSettings.botCount = 0;
            MatchSettings.lobbyCode = lobbyCode;
            SceneManager.LoadScene("Lobby");
        }
        else
        {
            ShowError("Impossibile unirsi alla lobby.");
        }
    }

    void ShowError(string msg)
    {
        errorText.text = msg;
        errorPopup.SetActive(true);
    }

    public void CloseError()
    {
        errorPopup.SetActive(false);
    }

    public void Back()
    {
        SceneManager.LoadScene("MainMenu");
    }
}