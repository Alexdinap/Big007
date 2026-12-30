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

    private readonly Dictionary<int, PlayerItemView> _items = new();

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
            _items[p.id] = item;
        }

        RefreshList();
    }

    private void Update()
    {
        if (!_items.Any()) return;
        RefreshList(); // semplice, puoi ottimizzare a evento più avanti
    }

    private void RefreshList()
    {
        foreach (var p in gameManager.players)
        {
            if (!_items.TryGetValue(p.id, out var view)) continue;

            string status = p.isAlive ? "Vivo" : "Eliminato";
            view.SetData(p.playerName, p.isAlive, p.hasGun, status);
        }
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