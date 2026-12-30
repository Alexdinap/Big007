using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Linq;
using UnityEngine.SceneManagement;

public class UIManager : MonoBehaviour
{
    [Header("Action Buttons")]
    public Button btnProtect;
    public Button btnReload;
    public Button btnShoot;

    [Header("Shoot Panel Targets")]
    public ShootTargetListUI shootList;

    [Header("Labels")]
    public TextMeshProUGUI gunHolderLabel;
    public TextMeshProUGUI actionInfoLabel;

    [Header("Popup")]
    public GameObject popupPanel;
    public TextMeshProUGUI popupText;

    [Header("Restart Button")]
    public Button btnRestart;

    [Header("Exit Button")]
    public Button btnExit;

    [Header("TimerBar")]
    public Image timerBar;

    [Header("Reference")]
    public GameManager gameManager;

    [Header("Shoot Selection")]
    public int pendingTargetId = -1;

    //public GameObject DeathPanel;


    // --------------------------------------------------------------
    // INIT
    // --------------------------------------------------------------
    void Awake()
    {
        if (!gameManager)
            gameManager = FindFirstObjectByType<GameManager>(UnityEngine.FindObjectsInactive.Include);

        if (!shootList)
            shootList = FindFirstObjectByType<ShootTargetListUI>(UnityEngine.FindObjectsInactive.Include);
    }

    void Start()
    {
        if (btnProtect) btnProtect.onClick.AddListener(OnProtect);
        if (btnReload) btnReload.onClick.AddListener(OnReload);
        if (btnShoot) btnShoot.onClick.AddListener(OnShoot);
        if (btnRestart) btnRestart.onClick.AddListener(RestartGame);
        if (btnExit) btnExit.onClick.AddListener(ExitGame);
        
        if (popupPanel) popupPanel.SetActive(false);
        if (actionInfoLabel) actionInfoLabel.text = "";

        if (shootList != null)
            shootList.gameObject.SetActive(false);
        
        //DeathPanel.SetActive(false);
    }


    // --------------------------------------------------------------
    // REFRESH
    // --------------------------------------------------------------
    void Update() => RefreshUI();

    public void RefreshUI()
    {
        if (!gameManager) return;

        var human = gameManager.players[gameManager.humanPlayerId];

        var gunHolder = gameManager.players.FirstOrDefault(p => p.hasGun);
        if (gunHolderLabel)
            gunHolderLabel.text = gunHolder.playerName + " ha la pistola";  

        if (!human.isAlive)
        {
            Safe(btnShoot, false);
            Safe(btnProtect, false);
            Safe(btnReload, false);
            CloseShootTargetsPanel();
            return;
        }

        if (human.hasGun)
        {
            Safe(btnShoot, true);
            Safe(btnProtect, false);
            Safe(btnReload, false);

            if (!shootList.gameObject.activeSelf)
                OpenShootTargetsPanel();
        }
        else
        {
            Safe(btnShoot, false);
            Safe(btnProtect, true);
            Safe(btnReload, true);

            CloseShootTargetsPanel();
        }

        if (timerBar)
            timerBar.fillAmount = gameManager.GetTimer01();
    }


    // --------------------------------------------------------------
    // SHOOT PANEL
    // --------------------------------------------------------------
    public void OpenShootTargetsPanel()
    {
        if (!shootList)
            shootList = FindFirstObjectByType<ShootTargetListUI>(UnityEngine.FindObjectsInactive.Include);

        if (!shootList) return;

        shootList.gameObject.SetActive(true);
        shootList.transform.SetAsLastSibling();

        RectTransform rt = shootList.transform as RectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1, 1);
        rt.anchoredPosition = new Vector2(-20f, -20f);
        rt.sizeDelta = new Vector2(320f, 400f);

        StartCoroutine(OpenAndRefreshTargetsNextFrame());
    }

    System.Collections.IEnumerator OpenAndRefreshTargetsNextFrame()
    {
        yield return null;
        shootList.RefreshTargets();
        Canvas.ForceUpdateCanvases();
    }

    public void CloseShootTargetsPanel()
    {
        if (shootList)
            shootList.gameObject.SetActive(false);
    }


    // --------------------------------------------------------------
    // SHOOT SELECTION
    // --------------------------------------------------------------
    public void SetPendingTarget(int id)
    {
        pendingTargetId = id;

        ShowActionInfo($"Bersaglio selezionato: {gameManager.players[id].playerName}. Premi SPARA per confermare.");

        // Aggiorna colori lista target
        var list = FindFirstObjectByType<ShootTargetListUI>();
        if (list)
            list.HighlightSelected(id);
    }

    public void ResetPendingTarget()
    {
        pendingTargetId = -1;
    }


    // --------------------------------------------------------------
    // BUTTON EVENTS
    // --------------------------------------------------------------
    public void OnProtect()
    {
        gameManager.UpdateHumanChoice(ActionType.Protect, -1);
        CloseShootTargetsPanel();
    }

    public void OnReload()
    {
        gameManager.UpdateHumanChoice(ActionType.Reload, -1);
        CloseShootTargetsPanel();
    }

    public void OnShoot()
    {
        var human = gameManager.players[gameManager.humanPlayerId];

        if (!human.hasGun)
        {
            ShowActionInfo("Non hai la pistola.");
            return;
        }

        if (pendingTargetId < 0)
        {
            ShowActionInfo("Seleziona prima un bersaglio!");
            OpenShootTargetsPanel();
            return;
        }

        gameManager.UpdateHumanChoice(ActionType.Shoot, pendingTargetId);
        ShowActionInfo($"Hai scelto di sparare a {gameManager.players[pendingTargetId].playerName}.");
        CloseShootTargetsPanel();
    }

    public void RestartGame()
    {
        SceneManager.LoadScene("Lobby");
    }

    public void ExitGame()
    {
        SceneManager.LoadScene("MainMenuScene");    
    }

    // --------------------------------------------------------------
    // POPUP
    // --------------------------------------------------------------
    public void ShowPopup(string message)
    {
        if (popupPanel)
        {
            popupPanel.SetActive(true);
            if (popupText)
                popupText.text = message;
        }
    }

    public void HidePopup()
    {
        if (popupPanel)
            popupPanel.SetActive(false);
    }


    // --------------------------------------------------------------
    // ACTION INFO
    // --------------------------------------------------------------
    public void ShowActionInfo(string msg)
    {
        if (actionInfoLabel)
            actionInfoLabel.text = msg;
    }

    public void ClearActionInfo()
    {
        if (actionInfoLabel)
            actionInfoLabel.text = "";
    }


    // --------------------------------------------------------------
    // UTIL
    // --------------------------------------------------------------
    private void Safe(Button b, bool s)
    {
        if (b != null) b.gameObject.SetActive(s);
    }
    /*public void ShowDeathScreen()
    {
        Debug.Log("SHOW DEATH PANEL");

        if (DeathPanel == null)
        {
            Debug.LogError("DeathPanel NULL!");
            return;
        }

        DeathPanel.SetActive(true);
        DeathPanel.transform.SetAsLastSibling();

        // sicurezza visiva
        DeathPanel.transform.localScale = Vector3.one;

        CanvasGroup cg = DeathPanel.GetComponent<CanvasGroup>();
        if (cg != null)
            cg.alpha = 1f;
    }*/
}