using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Linq;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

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
    public GameObject actionInfoPanel;
    public Button btnLeaveMatch;
    public Button btnMute;
    public GameObject leaveMatchConfirmPanel;
    public Button btnCancelLeaveMatch;
    public Button btnConfirmLeaveMatch;

    [Header("Popup")]
    public GameObject popupPanel;
    public TextMeshProUGUI popupText;

    [Header("Restart Button")]
    public Button btnRestart;

    [Header("Exit Button")]
    public Button btnExit;

    [Header("TimerBar")]
    public Image timerBar;
    public TMP_Text timerText;
    public TMP_Text protectStatusText;

    [Header("Reference")]
    public GameManager gameManager;

    [Header("Shoot Selection")]
    public int pendingTargetId = -1;
    private bool timerTickPlayed;

    [Header("Death Panel")]
    public GameObject DeathPanel;


    // --------------------------------------------------------------
    // INIT
    // --------------------------------------------------------------
    void Awake()
    {
        if (!gameManager)
            gameManager = FindFirstObjectByType<GameManager>(UnityEngine.FindObjectsInactive.Include);

        if (!shootList)
            shootList = FindFirstObjectByType<ShootTargetListUI>(UnityEngine.FindObjectsInactive.Include);

        if (!DeathPanel)
        {
            DeathPanel = UnityEngine.Object.FindObjectsByType<Transform>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)
                .Select(transform => transform.gameObject)
                .FirstOrDefault(go => go.name == "DeathPanel" && go.scene.IsValid());

            if (!DeathPanel)
                Debug.LogError("UIManager: DeathPanel non trovato nella scena.");
        }
    }

    void Start()
    {
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        if (popupPanel) popupPanel.SetActive(false);
        if (actionInfoLabel) actionInfoLabel.text = "";
        if (actionInfoPanel) actionInfoPanel.SetActive(false);
        if (leaveMatchConfirmPanel) leaveMatchConfirmPanel.SetActive(false);
        if (btnLeaveMatch)
            btnLeaveMatch.onClick.AddListener(ShowLeaveMatchConfirm);
        if (btnMute)
            btnMute.onClick.AddListener(ToggleMute);
        if (btnCancelLeaveMatch)
            btnCancelLeaveMatch.onClick.AddListener(CancelLeaveMatch);
        if (btnConfirmLeaveMatch)
            btnConfirmLeaveMatch.onClick.AddListener(ConfirmLeaveMatch);

        EnsureMobileInputFields();

        if (shootList != null)
            shootList.gameObject.SetActive(false);
        
        if (DeathPanel) DeathPanel.SetActive(false);
    }


    // --------------------------------------------------------------
    // REFRESH
    // --------------------------------------------------------------
    void Update()
    {
        RefreshUI();

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (leaveMatchConfirmPanel && leaveMatchConfirmPanel.activeSelf)
                CancelLeaveMatch();
            else
                ShowLeaveMatchConfirm();
        }
    }

    public void RefreshUI()
    {
        if (!gameManager) return;

        var human = gameManager.players[gameManager.humanPlayerId];

        if (actionInfoLabel && !human.hasGun)
            actionInfoLabel.text = "";

        var gunHolder = gameManager.players.FirstOrDefault(p => p.hasGun);
        if (gunHolderLabel && gunHolder != null)
            gunHolderLabel.text = gunHolder.playerName == "Tu"
                ? "Tu hai la pistola"
                : gunHolder.playerName + " ha la pistola";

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

            if (btnShoot)
                btnShoot.interactable = true;

            CloseShootTargetsPanel();
        }
        else
        {
            Safe(btnShoot, false);
            Safe(btnProtect, true);
            Safe(btnReload, true);

            bool stalling = human.inStall ||
                            (human.ammoBase + human.ammoExtra >= MatchSettings.maxAmmo &&
                             human.consecutiveProtects >= MatchSettings.maxConsecutiveProtects);
            if (btnProtect) btnProtect.interactable = !stalling;
            if (btnReload) btnReload.interactable = !stalling;

            CloseShootTargetsPanel();
        }

        float timer01 = gameManager.GetTimer01();
        if (timer01 <= 0.30f && !timerTickPlayed)
        {
            timerTickPlayed = true;
            AudioManager.Instance?.PlayTimerTick();
        }
        else if (timer01 > 0.30f)
        {
            timerTickPlayed = false;
        }

        if (timerBar)
        {
            timerBar.fillAmount = timer01;
            timerBar.transform.SetAsLastSibling();
            timerBar.color = timer01 <= 0.30f
                ? new Color(0.851f, 0.255f, 0.231f, 1f)
                : new Color(0.910f, 0.714f, 0.294f, 1f);
        }

        if (timerText)
            timerText.text = Mathf.CeilToInt(gameManager.GetTimerRaw()).ToString("0") + "s";

        if (protectStatusText)
        {
            var local = gameManager.players.FirstOrDefault(p => p.playerId == gameManager.localPlayerId);
            if (local != null)
                protectStatusText.text = local.inStall
                    ? "STALLO"
                    : $"Scudo {local.consecutiveProtects}/{MatchSettings.maxConsecutiveProtects}";
        }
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
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 240f);
        rt.sizeDelta = new Vector2(650f, 250f);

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
        var human = gameManager.players[gameManager.humanPlayerId];
        if (!human.hasGun)
        {
            pendingTargetId = -1;
            return;
        }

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

        int ammo = human.ammoBase + human.ammoExtra;
        if (ammo > 0 && pendingTargetId < 0)
        {
            ShowActionInfo("Seleziona prima un bersaglio!");
            OpenShootTargetsPanel();
            return;
        }

        gameManager.UpdateHumanChoice(ActionType.Shoot, pendingTargetId);
        ShowActionInfo($"Hai scelto di sparare a {gameManager.players[pendingTargetId].playerName}.");
        CloseShootTargetsPanel();
    }

    public void ShowLeaveMatchConfirm()
    {
        if (leaveMatchConfirmPanel)
            leaveMatchConfirmPanel.SetActive(true);
    }

    public void CancelLeaveMatch()
    {
        if (leaveMatchConfirmPanel)
            leaveMatchConfirmPanel.SetActive(false);
    }

    public void ToggleMute()
    {
        if (AudioManager.Instance)
            AudioManager.Instance.ToggleMute();
    }

    public void ConfirmLeaveMatch()
    {
        if (leaveMatchConfirmPanel)
            leaveMatchConfirmPanel.SetActive(false);

        var session = FindFirstObjectByType<NetworkSessionManager>(UnityEngine.FindObjectsInactive.Include);
        if (session)
            _ = session.ShutdownAsync();

        var lobbyService = FindFirstObjectByType<RelayLobbyService>(UnityEngine.FindObjectsInactive.Include);
        if (lobbyService)
            _ = lobbyService.LeaveSessionAsync();

        SceneManager.LoadScene("MainMenu");
    }

    private void OnDestroy()
    {
        if (btnLeaveMatch) btnLeaveMatch.onClick.RemoveListener(ShowLeaveMatchConfirm);
        if (btnCancelLeaveMatch) btnCancelLeaveMatch.onClick.RemoveListener(CancelLeaveMatch);
        if (btnConfirmLeaveMatch) btnConfirmLeaveMatch.onClick.RemoveListener(ConfirmLeaveMatch);
        if (btnMute) btnMute.onClick.RemoveListener(ToggleMute);
    }

    public void RestartGame()
    {
        SceneManager.LoadScene("Lobby");
    }

    public void ExitGame()
    {
        SceneManager.LoadScene("MainMenu");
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
        if (actionInfoPanel)
            actionInfoPanel.SetActive(!string.IsNullOrWhiteSpace(msg));
    }

    public void ClearActionInfo()
    {
        if (actionInfoLabel)
            actionInfoLabel.text = "";
        if (actionInfoPanel)
            actionInfoPanel.SetActive(false);
    }


    // --------------------------------------------------------------
    // UTIL
    // --------------------------------------------------------------
    private void Safe(Button b, bool s)
    {
        if (b != null) b.gameObject.SetActive(s);
    }

    private void EnsureMobileInputFields()
    {
        var fields = FindObjectsByType<TMP_InputField>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None);
        foreach (var field in fields)
        {
            if (field.characterLimit <= 0)
                field.characterLimit = field.contentType == TMP_InputField.ContentType.Password ? 32 : 64;
        }
    }
    public void ShowDeathScreen()
    {
        Debug.Log("SHOW DEATH PANEL");

        if (DeathPanel == null)
        {
            Debug.LogError("DeathPanel NULL!");
            return;
        }

        DeathPanel.SetActive(true);
        DeathPanel.transform.SetAsLastSibling();

        if (btnRestart) btnRestart.gameObject.SetActive(true);
        if (btnExit) btnExit.gameObject.SetActive(true);

        // sicurezza visiva
        DeathPanel.transform.localScale = Vector3.one;

        CanvasGroup cg = DeathPanel.GetComponent<CanvasGroup>();
        if (cg != null)
            cg.alpha = 1f;
    }
}