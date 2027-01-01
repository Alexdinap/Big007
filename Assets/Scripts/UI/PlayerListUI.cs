using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections; // per coroutine
using System.Linq;

public class PlayerListUI : MonoBehaviour
{
    [Header("References")]
    public GameManager gameManager;

    [Header("List Root")]
    public RectTransform contentRoot;           // Content della ScrollView
    public PlayerItemView playerItemPrefab;     // Prefab NUOVO
    public TMP_Text headerText;

    private readonly Dictionary<int, PlayerItemView> _items = new();
    private int pendingTargetId = -1;

    private void Awake()
    {
        if (!gameManager) gameManager = FindFirstObjectByType<GameManager>();
    }

    private IEnumerator Start()
    {
        // Attendi un frame per essere certo che GameManager.Start() abbia creato i player
        yield return null;
        RebuildList();
    }

    public void RebuildList()
    {
        if (!gameManager || !contentRoot || !playerItemPrefab)
        {
            Debug.LogWarning("[PlayerListUI] RebuildList: riferimenti mancanti");
            return;
        }

        // Pulisci
        for (int i = contentRoot.childCount - 1; i >= 0; i--)
            Destroy(contentRoot.GetChild(i).gameObject);
        _items.Clear();

        // Crea righe
        foreach (var p in gameManager.players)
        {
            var item = Instantiate(playerItemPrefab, contentRoot);
            item.name = $"PlayerItem_{p.id}";
            item.SetData(p.playerName, p.isAlive, p.hasGun,
                p.isAlive ? p.lastTurnStatus : "Eliminato",
                p.lives, p.ammoBase + p.ammoExtra,
                MatchSettings.publicAmmo, p.id == gameManager.humanPlayerId,
                p.id, SelectTarget);
            _items[p.id] = item;
        }

        RefreshList();
    }

    private void Update()
    {
        if (!_items.Any()) return;
        RefreshList(); // semplice, puoi ottimizzare a evento più avanti
    }

    private void OnDestroy()
    {
        StopAllCoroutines();
    }

    private void RefreshList()
    {
        int alive = gameManager.players.Count(p => p.isAlive);
        int turn = Mathf.Max(1, gameManager.TurnNumber);
        if (headerText)
            headerText.text = $"Partita • Turno {turn} • Vivi: {alive}/{gameManager.players.Count}";

        foreach (var p in gameManager.players)
        {
            if (!_items.TryGetValue(p.id, out var view)) continue;

            string status = p.isAlive ? p.lastTurnStatus : "Eliminato";
            view.SetData(p.playerName, p.isAlive, p.hasGun, status,
                p.lives, p.ammoBase + p.ammoExtra,
                MatchSettings.publicAmmo, p.id == gameManager.humanPlayerId,
                p.id, SelectTarget);
            view.SetSelected(p.id == pendingTargetId);
        }
    }

    private void SelectTarget(int id)
    {
        var human = gameManager.players.FirstOrDefault(p => p.id == gameManager.humanPlayerId);
        var target = gameManager.players.FirstOrDefault(p => p.id == id);
        if (human == null || target == null || !human.hasGun || !target.isAlive ||
            id == gameManager.humanPlayerId)
            return;

        pendingTargetId = id;
        gameManager.SelectTargetFromPlayerList(id);
        RefreshList();
    }
    /*public void ForceRefreshShootTargets()
    {
        if (panelShootTargets != null)
        {
            var list = panelShootTargets.GetComponent<ShootTargetListUI>();
            if (list != null) list.RefreshTargets();
        }
    }*/
}