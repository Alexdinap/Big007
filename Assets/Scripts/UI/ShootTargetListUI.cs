using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Linq;
using System.Collections.Generic;

public class ShootTargetListUI : MonoBehaviour
{
    public GameManager gameManager;
    public RectTransform contentRoot;
    public GameObject targetItemPrefab;
private readonly List<TargetItemView> itemViews = new();

    void Awake()
    {
        if (!gameManager)
            gameManager = FindFirstObjectByType<GameManager>();

        if (!contentRoot)
        {
            // trova il content automaticamente
            var sr = GetComponentInChildren<ScrollRect>(true);
            if (sr != null) contentRoot = sr.content;
        }
    }

    void OnEnable()
    {
        RefreshTargets();
    }

    public void RefreshTargets()
    {
        itemViews.Clear();

        if (!gameManager || !contentRoot || !targetItemPrefab)
        {
            Debug.LogError("[Targets] wiring mancante: gameManager/contentRoot/prefab");
            return;
        }

        // Pulizia
        for (int i = contentRoot.childCount - 1; i >= 0; i--)
            Destroy(contentRoot.GetChild(i).gameObject);

        int humanId = gameManager.humanPlayerId;

        var targets = gameManager.players
            .Where(p => p.isAlive && p.id != humanId)
            .ToList();

        foreach (var t in targets)
        {
            GameObject go = Instantiate(targetItemPrefab, contentRoot);
            go.name = $"TargetItem_{t.id}";

            var le = go.GetComponent<LayoutElement>();
            if (!le) le = go.AddComponent<LayoutElement>();
            if (le.preferredHeight <= 0f) le.preferredHeight = 56f;

            var itemView = go.GetComponent<TargetItemView>();
            if (!itemView)
            {
                Debug.LogError("[Targets] TargetItemView mancante sul prefab.");
                continue;
            }

            int id = t.id;

            itemView.Setup(t.playerName, () =>
            {
                var ui = FindFirstObjectByType<UIManager>();
                if (ui != null)
                {
                    ui.SetPendingTarget(id);
                }
            });

            // Salva questo item nella lista
            itemViews.Add(itemView);
        }

        // Ricostruzione layout
        LayoutRebuilder.ForceRebuildLayoutImmediate(contentRoot);
        var sr = GetComponentInChildren<ScrollRect>(true);
        if (sr) sr.verticalNormalizedPosition = 1f;

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(contentRoot);
    }

    public void HighlightSelected(int pendingId)
    {
        foreach (var v in itemViews)
        {
            // il nome è "TargetItem_<id>"
            int id = ExtractIdFromName(v.gameObject.name);
            v.SetSelected(id == pendingId);
        }
    }

    private int ExtractIdFromName(string name)
    {
        // TargetItem_3
        if (name.StartsWith("TargetItem_"))
        {
            var part = name.Substring("TargetItem_".Length);
            if (int.TryParse(part, out int id))
                return id;
        }
        return -1;
    }
}