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
            reloadProgress = 0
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
        ui.ClearActionInfo();

        actions.Clear();
        choosingPhase = true;
        timer = turnTime;

        // CHIUSURA POPUP FATTA SULL’UI MANAGER
        ui?.HidePopup();

        if (!players[currentGunHolder].isAlive)
            PassGunToNextAlive();

        tableManager.currentTurnPlayerId = players[currentGunHolder].playerId;
        tableManager.Initialize(players, localPlayerId);

    }


    // ============================================
    // SCELTA UMANA
    // ============================================

    public void UpdateHumanChoice(ActionType type, int target)
    {
        var human = players[humanPlayerId];
        if (!human.isAlive || !choosingPhase) return;

        if (human.hasGun)
        {
            if (type != ActionType.Shoot)
            {
                Debug.LogWarning("Con la pistola puoi solo sparare.");
                return;
            }

            if (!IsValidTarget(target))
            {
                Debug.LogWarning("Target non valido.");
                return;
            }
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

            if (bot.hasGun && ammo > 0)
            {
                a.action = ActionType.Shoot;

                var target = players
                    .Where(p => p.isAlive && p.id != bot.id)
                    .OrderBy(x => UnityEngine.Random.value)
                    .First();

                a.targetId = target.id;
            }
            else
            {
                // ✅ se non ha ammo → NON spara
                if (ammo < 5)
                {
                    a.action = ActionType.Reload;
                }
                else
                {
                    bool protect = UnityEngine.Random.value < 0.5f;
                    a.action = protect ? ActionType.Protect : ActionType.Reload;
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
        var shot = actions.FirstOrDefault(a => a.action == ActionType.Shoot);
        
        if (shot != null)
        {
            var shooter = players.FirstOrDefault(p => p.id == shot.playerId);
            var target  = players.FirstOrDefault(p => p.id == shot.targetId);

            if (shooter == null || target == null)
            {
                Debug.LogError("Shooter o Target null!");
                return;
            }

            int shooterAmmo = shooter.ammoBase + shooter.ammoExtra;

            // ✅ se non ha ammo → niente sparo
            if (shooterAmmo <= 0)
            {
                ui.ShowActionInfo($"{shooter.playerName} ha premuto il grilletto... ma è scarico!");
                return;
            }

            // ✅ animazione sparo
            tableManager.PlayShoot(shooter.playerId, target.playerId);

            if (shooter.isAlive && target.isAlive)
            {
                // ✅ consuma 1 proiettile
                if (shooter.ammoExtra > 0)
                    shooter.ammoExtra--;
                else if (shooter.ammoBase > 0)
                    shooter.ammoBase--;

                var defAction = actions.FirstOrDefault(a => a.playerId == target.id);

                // PROTEZIONE
                if (defAction != null && defAction.action == ActionType.Protect)
                {
                    defAction.protectedSuccessfully = true;
                    ui.ShowActionInfo($"{target.playerName} ha parato il colpo!");
                }
                else
                {
                    // IL COLPO PASSA
                    target.isAlive = false;
                    ui.ShowActionInfo($"{target.playerName} è stato eliminato!");

                    /*
                    if (target.playerId == localPlayerId)
                        ui.ShowDeathScreen();
                    */
                }
            }
        }
        else
        {
            // NESSUNO HA SPARATO
            ui.ShowActionInfo("Nessuno ha sparato.");
        }

        // RICARICA
        foreach (var a in actions)
        {
            if (a.action == ActionType.Reload)
            {
                var p = players[a.playerId];
                if (!p.isAlive) continue;

                p.reloadProgress++;

                
                int currentAmmo = p.ammoBase + p.ammoExtra;

                if (currentAmmo < 5)
                {
                    p.ammoExtra++;
                }
            }
        }

        PassGunToNextAlive();
        ShowTurnSummary();

        if (!CheckVictory())
            BeginRound();

        var localPlayer = players.Find(p => p.playerId == localPlayerId);
        ammoUI.UpdateAmmo(localPlayer);
    }

    void PassGunToNextAlive()
    {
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
        // non puoi selezionare te stesso
        if (target.id == humanPlayerId)
            return;

        // non puoi selezionare morti
        if (!target.isAlive)
            return;

        selectedTargetId = target.id;
        //target da evidenziare

        Debug.Log("Target selezionato: " + target.playerName);
    }
}