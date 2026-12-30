using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;

public class Lobby : MonoBehaviour
{
    public Button StartButton;
    public Button QuitButton;

    //nameInput.text = PlayerProfile.PlayerName;

    public void StartMatch()
    {
        SceneManager.LoadScene("Partita");
    }

    public void Quit()
    {
        SceneManager.LoadScene("MainMenu");
    }
}
