using UnityEngine;
using System.Collections.Generic;
using System;

public class TableManager : MonoBehaviour
{
    [Header("Setup")]
    public RectTransform playerContainer;
    public GameObject playerPrefab;

    private List<PlayerData> players = new List<PlayerData>();
    private List<RectTransform> playerUIs = new List<RectTransform>();
    private List<PlayerData> orderedPlayers = new List<PlayerData>();

    public string localPlayerId;
    public string currentTurnPlayerId;
    public BulletLineUI bulletLine;

    public Action<PlayerData> OnPlayerSelected;

    public void Initialize(List<PlayerData> playerList, string myId)
    {
        players = playerList;
        localPlayerId = myId;

        BuildOrderedPlayers();
        SpawnPlayers();
        ArrangePlayers();
    }

    void BuildOrderedPlayers()
    {
        orderedPlayers.Clear();

        int myIndex = players.FindIndex(p => p.playerId == localPlayerId);

        for (int i = 0; i < players.Count; i++)
        {
            int index = (myIndex + i) % players.Count;
            orderedPlayers.Add(players[index]);
        }
    }

    void SpawnPlayers()
    {
        foreach (Transform child in playerContainer)
            Destroy(child.gameObject);

        playerUIs.Clear();

        foreach (var player in orderedPlayers)
        {
            GameObject obj = Instantiate(playerPrefab, playerContainer);

            PlayerUI ui = obj.GetComponent<PlayerUI>();
            ui.Setup(player);

            // ✅ click collegato
            ui.OnClicked += HandleClick;

            playerUIs.Add(obj.GetComponent<RectTransform>());
        }
    }

    void HandleClick(PlayerData player)
    {
        OnPlayerSelected?.Invoke(player);
    }

    void ArrangePlayers()
    {
        int count = orderedPlayers.Count;

        int othersCount = count - 1;
        if (othersCount <= 0) return;

        float maxWidth = Mathf.Lerp(400f, 1500f, Mathf.InverseLerp(2, 20, count));
        float spacing = maxWidth / Mathf.Max(othersCount - 1, 1);
        float curveAmount = Mathf.Lerp(30f, 110f, Mathf.InverseLerp(2, 20, count));

        int visualSlot = 0;

        for (int i = 0; i < count; i++)
        {
            RectTransform rt = playerUIs[i];
            PlayerData player = orderedPlayers[i];

            // ❌ nascondi player locale
            if (player.playerId == localPlayerId)
            {
                rt.gameObject.SetActive(false);
                continue;
            }

            rt.gameObject.SetActive(true);

            float x = -maxWidth / 2 + visualSlot * spacing;

            float t = othersCount > 1 ? (float)visualSlot / (othersCount - 1) : 0.5f;
            float centered = t - 0.5f;

            float y = -Mathf.Abs(centered) * curveAmount;

            rt.anchoredPosition = new Vector2(x, y);

            float tilt = centered * -25f;
            rt.rotation = Quaternion.Euler(0, 0, tilt);

            float globalScale = Mathf.Lerp(1.05f, 0.34f, Mathf.InverseLerp(3, 20, count));
            float perspectiveScale = 1f - Mathf.Abs(centered) * 0.2f;
            rt.localScale = Vector3.one * (globalScale * perspectiveScale);

            // ✅ UI
            PlayerUI ui = rt.GetComponent<PlayerUI>();

            if (ui != null)
            {
                bool isTurn = player.playerId == currentTurnPlayerId;
                ui.SetHighlight(isTurn);
                ui.UpdateStatus(player);
            }

            visualSlot++;
        }
    }

    public void PlayShoot(string shooterId, string targetId)
    {
        RectTransform shooterRT = null;
        RectTransform targetRT = null;

        for (int i = 0; i < orderedPlayers.Count; i++)
        {
            if (!playerUIs[i].gameObject.activeSelf)
                continue; // ✅ IGNORA oggetti disattivi

            if (orderedPlayers[i].playerId == shooterId)
                shooterRT = playerUIs[i];

            if (orderedPlayers[i].playerId == targetId)
                targetRT = playerUIs[i];
        }

        if (shooterRT != null && targetRT != null)
        {
            Vector3 start = shooterRT.position;
            Vector3 end = targetRT.position;

            if (bulletLine != null)
                bulletLine.Shoot(start, end);

            PlayerUI shooterUI = shooterRT.GetComponent<PlayerUI>();
            PlayerUI targetUI = targetRT.GetComponent<PlayerUI>();

            if (shooterUI != null && shooterUI.gameObject.activeInHierarchy)
                shooterUI.PlayShootEffect();

            if (targetUI != null && targetUI.gameObject.activeInHierarchy)
                targetUI.PlayHitEffect();
        }
    }

    public void PlayProtect(string targetId)
    {
        for (int i = 0; i < orderedPlayers.Count; i++)
        {
            if (orderedPlayers[i].playerId == targetId)
            {
                PlayerUI ui = playerUIs[i].GetComponent<PlayerUI>();
                if (ui != null && ui.gameObject.activeInHierarchy)
                    ui.PlayProtectEffect();
                break;
            }
        }

    }

    public void PlayClick(string shooterId)
    {
        for (int i = 0; i < orderedPlayers.Count; i++)
        {
            if (orderedPlayers[i].playerId == shooterId)
            {
                PlayerUI ui = playerUIs[i].GetComponent<PlayerUI>();
                if (ui != null)
                    ui.PlayClickEffect();
                break;
            }
        }
    }
}