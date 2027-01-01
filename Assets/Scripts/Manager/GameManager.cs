using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using UnityEngine.EventSystems;
using System;


public class GameManager : MonoBehaviour
{
    public List<PlayerData> players = new List<PlayerData>();

    public TableManager tableManager;

    public int humanPlayerId = 0;
    public int currentGunHolder = 0;

    private List<RoundAction> actions = new List<RoundAction>();

    // Planning Phase
    public float turnTime = 10f;
    private float timer;
    
    private bool choosingPhase = false;

    public GameObject btn_Restart;
    public GameObject btn_Exit;

    public string localPlayerId;    
    private int selectedTargetId = -1;

    public AmmoUI ammoUI;


    private UIManager ui;   // riferimento all’UI Manager
    private int turnNumber = 1;
    public int TurnNumber => turnNumber;

    void Start()
    {
        if (btn_Restart != null)
            btn_Restart.SetActive(false);

        if (btn_Exit != null)
            btn_Exit.SetActive(false);

        players.Clear();

        // umano
        AddPlayer("Tu", 0);

        // bot
        for (int i = 0; i < MatchSettings.botCount; i++)
        {
            AddPlayer($"Bot-{i + 1}", i + 1);
        }

        localPlayerId = "0";

        tableManager.Initialize(players, localPlayerId);
        tableManager.OnPlayerSelected += OnPlayerClicked;

        Debug.Log("[GM] players creati: " + players.Count);

        int randomGunHolder = UnityEngine.Random.Range(0, players.Count);
        GiveGunTo(randomGunHolder);
        players[randomGunHolder].ammoBase = MatchSettings.initialAmmoWithGun;

        ui = FindFirstObjectByType<UIManager>(UnityEngine.FindObjectsInactive.Include);

        BeginRound();
    }

    void Update()
    {
        if (!choosingPhase) return;

        timer -= Time.deltaTime;

        int alive = players.Count(p => p.isAlive);
        int selected = actions.Count(a => players[a.playerId].isAlive);

        bool allChosen = selected >= alive;

        if (allChosen || timer <= 0f)
        {
            choosingPhase = false;

            GenerateMissingBotActions();
            ResolveTurn();
        }
    }


    void AddPlayer(string name, int id)
    {
        players.Add(new PlayerData(id.ToString(), name)
        {
            id = id,
            isAlive = true,
            hasGun = false,
            ammoExtra = 0,
            ammoBase = 0,
            reloadProgress = 0,
            lives = MatchSettings.startingLives,
            consecutiveProtects = 0,
            inStall = false
        });
    }


    void GiveGunTo(int id)
    {
        foreach (var p in players)
            p.hasGun = false;

        players[id].hasGun = true;
        currentGunHolder = id;
    }


    // ============================================
    // ROUND
    // ============================================

    public void BeginRound()
    {
        ui?.ClearActionInfo();

        actions.Clear();
        choosingPhase = true;
        timer = turnTime;

        // CHIUSURA POPUP FATTA SULL’UI MANAGER
        ui?.HidePopup();

        if (!players[currentGunHolder].isAlive)
            PassGunToNextAlive();

        tableManager.currentTurnPlayerId = players[currentGunHolder].playerId;
        tableManager.Initialize(players, localPlayerId);

        if (ammoUI)
            ammoUI.UpdateAmmo(players.Find(p => p.playerId == localPlayerId));

    }


    // ============================================
    // SCELTA UMANA
    // ============================================

    public void UpdateHumanChoice(ActionType type, int target)
    {
        var human = players[humanPlayerId];
        if (!human.isAlive || !choosingPhase) return;

        int ammo = human.ammoBase + human.ammoExtra;
        if (!human.hasGun && ammo >= MatchSettings.maxAmmo &&
            human.consecutiveProtects >= MatchSettings.maxConsecutiveProtects)
        {
            actions.RemoveAll(a => a.playerId == humanPlayerId);
            actions.Add(new RoundAction
            {
                playerId = humanPlayerId,
                action = ActionType.Stall,
                targetId = -1
            });
            human.inStall = true;
            ui?.ShowActionInfo("STALLO: protezione temporaneamente bloccata");
            return;
        }

        if (human.hasGun)
        {
            if (type != ActionType.Shoot)
            {
                Debug.LogWarning("Con la pistola puoi solo sparare.");
                return;
            }

            if (ammo > 0 && !IsValidTarget(target))
            {
                Debug.LogWarning("Target non valido.");
                return;
            }

            target = ammo > 0 ? target : -1;
        }
        else
        {
            if (type == ActionType.Shoot)
            {
                Debug.LogWarning("Non hai la pistola: non puoi sparare.");
                return;
            }
            target = -1;
        }

        actions.RemoveAll(a => a.playerId == humanPlayerId);

        actions.Add(new RoundAction
        {
            playerId = humanPlayerId,
            action = type,
            targetId = target,
            protectedSuccessfully = false
        });

        Debug.Log("[SCELTA UMANA] " + human.playerName + " → " + type);
    }


    bool IsValidTarget(int id)
    {
        return id >= 0 &&
               id < players.Count &&
               players[id].isAlive &&
               id != humanPlayerId;
    }


    // ============================================
    // BOT
    // ============================================

    void GenerateMissingBotActions()
    {
        foreach (var bot in players)
        {
            if (!bot.isAlive || bot.id == humanPlayerId)
                continue;

            if (actions.Any(a => a.playerId == bot.id))
                continue;

            RoundAction a = new RoundAction();
            a.playerId = bot.id;

            int ammo = bot.ammoBase + bot.ammoExtra;

            if (bot.inStall)
            {
                bot.inStall = false;
                bot.consecutiveProtects = 0;
                a.action = ActionType.Stall;
            }
            else if (bot.hasGun)
            {
                a.action = ammo > 0 ? ActionType.Shoot : ActionType.Shoot;
                var targets = players.Where(p => p.isAlive && p.id != bot.id).ToList();
                if (targets.Count > 0)
                    a.targetId = targets[UnityEngine.Random.Range(0, targets.Count)].id;
            }
            else if (ammo >= MatchSettings.maxAmmo &&
                     bot.consecutiveProtects >= MatchSettings.maxConsecutiveProtects)
            {
                bot.inStall = true;
                a.action = ActionType.Stall;
            }
            else
            {
                if (ammo < MatchSettings.maxAmmo)
                {
                    a.action = UnityEngine.Random.value < 0.35f && bot.consecutiveProtects > 0
                        ? ActionType.Protect
                        : ActionType.Reload;
                }
                else
                {
                    a.action = bot.consecutiveProtects < MatchSettings.maxConsecutiveProtects &&
                               UnityEngine.Random.value < 0.5f
                        ? ActionType.Protect
                        : ActionType.Reload;
                }

                a.targetId = -1;
            }

            actions.Add(a);
        }
    }


    // ============================================
    // RISOLUZIONE
    // ============================================

    void ResolveTurn()
    {
        foreach (var p in players.Where(p => p.isAlive))
        {
            var action = actions.FirstOrDefault(a => a.playerId == p.id);
            if (action == null)
            {
                p.lastTurnStatus = "Vulnerabile";
                continue;
            }

            p.consecutiveProtects = action.action == ActionType.Protect
                ? p.consecutiveProtects + 1
                : 0;

            p.lastTurnStatus = action.action switch
            {
                ActionType.Protect => "Parato",
                ActionType.Reload => "Ricarica",
                ActionType.Stall => "Stallo",
                ActionType.Shoot => "Sparato",
                _ => "In attesa"
            };
        }

        if (AudioManager.Instance)
            AudioManager.Instance.PlayTurn();

        var shots = actions.Where(a => a.action == ActionType.Shoot).ToList();
        foreach (var shot in shots)
        {
            var shooter = players.FirstOrDefault(p => p.id == shot.playerId);
            if (shooter == null || !shooter.isAlive)
                continue;

            int ammo = shooter.ammoBase + shooter.ammoExtra;
            if (ammo <= 0)
            {
                tableManager.PlayClick(shooter.playerId);
                shooter.lastTurnStatus = "Click!";
                AudioManager.Instance?.PlayEmpty();
                AudioManager.Instance?.Vibrate();
                ui?.ShowActionInfo($"{shooter.playerName}: CLICK!");
                Debug.Log($"[CLICK A VUOTO] {shooter.playerName}");
                continue;
            }

            var target = players.FirstOrDefault(p => p.id == shot.targetId);
            if (target == null || !target.isAlive)
                continue;

            if (shooter.ammoExtra > 0)
                shooter.ammoExtra--;
            else
                shooter.ammoBase--;

            tableManager.PlayShoot(shooter.playerId, target.playerId);
            AudioManager.Instance?.PlayShoot();
            AudioManager.Instance?.Vibrate();

            var targetAction = actions.FirstOrDefault(a => a.playerId == target.id);
            if (targetAction != null && targetAction.action == ActionType.Protect)
            {
                targetAction.protectedSuccessfully = true;
                tableManager.PlayProtect(target.playerId);
                AudioManager.Instance?.PlayShieldBlock();
                target.lastTurnStatus = "Parato";
                ui?.ShowActionInfo($"{target.playerName} ha parato il colpo!");
            }
            else
            {
                target.lives = Mathf.Max(0, target.lives - 1);
                AudioManager.Instance?.PlayHit();
                AudioManager.Instance?.Vibrate();
                if (target.lives <= 0)
                {
                    target.isAlive = false;
                    target.lastTurnStatus = "Eliminato";
                    ui?.ShowActionInfo($"{target.playerName} è stato eliminato!");

                    if (target.playerId == localPlayerId)
                        ui?.ShowDeathScreen();
                }
                else
                {
                    target.lastTurnStatus = "Colpo subito";
                    ui?.ShowActionInfo($"{target.playerName} perde una vita ({target.lives} rimaste)");
                }
            }
        }

        foreach (var a in actions.Where(a => a.action == ActionType.Reload))
        {
            var p = players.FirstOrDefault(x => x.id == a.playerId);
            if (p == null || !p.isAlive) continue;

            int currentAmmo = p.ammoBase + p.ammoExtra;
            if (currentAmmo < MatchSettings.maxAmmo)
                p.ammoExtra++;

            p.lastTurnStatus = "Ricarica";
            AudioManager.Instance?.PlayReload();
        }

        foreach (var a in actions.Where(a => a.action == ActionType.Stall))
        {
            var p = players.FirstOrDefault(x => x.id == a.playerId);
            if (p != null)
                p.inStall = true;
        }

        PassGunToNextAlive();
        ShowTurnSummary();
        turnNumber++;

        if (!CheckVictory())
            BeginRound();

        var localPlayer = players.Find(p => p.playerId == localPlayerId);
        if (localPlayer == null)
        {
            Debug.LogError($"ResolveTurn: local player '{localPlayerId}' non trovato.");
            return;
        }

        if (ammoUI == null)
        {
            Debug.LogError("ResolveTurn: AmmoUI non assegnato nell'Inspector.");
            return;
        }

        ammoUI.UpdateAmmo(localPlayer);
    }

    void PassGunToNextAlive()
    {
        var alive = players.Where(p => p.isAlive).ToList();
        if (alive.Count == 0) return;

        if (MatchSettings.randomGunPass && alive.Count > 1)
        {
            var candidates = alive.Where(p => p.id != currentGunHolder).ToList();
            GiveGunTo(candidates[UnityEngine.Random.Range(0, candidates.Count)].id);
            return;
        }

        int i = currentGunHolder;
        do
        {
            i = (i + 1) % players.Count;
        }
        while (!players[i].isAlive);

        GiveGunTo(i);
    }


    // ============================================
    // UI SUMMARY
    // ============================================

    void ShowTurnSummary()
    {
        if (!ui) return;

        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        sb.AppendLine("FINE TURNO\n");

        var shot = actions.FirstOrDefault(a => a.action == ActionType.Shoot);
        if (shot != null)
        {
            var s = players[shot.playerId];
            var t = players[shot.targetId];
            sb.AppendLine($"{s.playerName} ha sparato a {t.playerName}");

            var tAct = actions.FirstOrDefault(a => a.playerId == t.id);
            if (tAct != null && tAct.protectedSuccessfully)
                sb.AppendLine("Il colpo è stato parato!");
            else if (!t.isAlive)
                sb.AppendLine($"{t.playerName} è stato eliminato!");
        }
        else
        {
            sb.AppendLine("Nessuno ha sparato.");
        }

        sb.AppendLine($"\nGiocatori vivi: {players.Count(p => p.isAlive)}");
        sb.AppendLine($"Ora la pistola è di: {players[currentGunHolder].playerName}");

        ui.ShowPopup(sb.ToString());
    }


    // ============================================
    // VITTORIA
    // ============================================

    bool CheckVictory()
    {
        var alive = players.Where(p => p.isAlive).ToList();
        if (alive.Count == 1)
        {
            string msg = alive[0].id == humanPlayerId ?
                "Hai vinto!" :
                $"{alive[0].playerName} ha vinto!";

            ui.ShowPopup(msg);

            if (btn_Restart) btn_Restart.SetActive(true);
            if (btn_Exit) btn_Exit.SetActive(true);
            return true;
        }
        return false;
    }


    // ============================================
    // TIMER
    // ============================================

    public float GetTimer01()
    {
        return Mathf.Clamp01(timer / turnTime);
    }

    public float GetTimerRaw()
    {
        return timer;
    }

    // ============================================
    // OTHER
    // ============================================

    void OnPlayerClicked(PlayerData target)
    {
        var human = players.FirstOrDefault(p => p.id == humanPlayerId);
        if (human == null || !human.isAlive || !human.hasGun)
            return;

        if (!choosingPhase)
            return;

        // non puoi selezionare te stesso
        if (target.id == humanPlayerId)
            return;

        // non puoi selezionare morti
        if (!target.isAlive)
            return;

        selectedTargetId = target.id;
        ui?.SetPendingTarget(target.id);

        Debug.Log("Target selezionato: " + target.playerName);
    }

    public void SelectTargetFromPlayerList(int targetId)
    {
        var target = players.FirstOrDefault(p => p.id == targetId);
        if (target == null || !target.isAlive)
            return;

        OnPlayerClicked(target);
    }
}