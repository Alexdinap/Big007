using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class JoinMenuUI : MonoBehaviour
{
    public TMP_InputField passwordInput;
    public GameObject errorPopup;
    public TMP_Text errorText;

    void Start()
    {
        if (errorPopup) errorPopup.SetActive(false);
    }

    public void JoinMatch()
    {
        string pwd = passwordInput.text;

        if (pwd != MatchSettings.roomPassword)
        {
            ShowError("Password errata!");
            return;
        }

        MatchSettings.isHost = false;
        MatchSettings.botCount = 0; // niente bot per chi si unisce

        SceneManager.LoadScene("Lobby");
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