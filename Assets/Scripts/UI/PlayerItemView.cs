using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using UnityEngine.EventSystems;

public class PlayerItemView : MonoBehaviour, IPointerClickHandler
{
    [Header("Refs")]
    [SerializeField] private TMP_Text playerNameText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Image background;
    [SerializeField] private TMP_Text hpText;
    [SerializeField] private TMP_Text ammoText;
    [SerializeField] private Image selectedOutline;

    private int playerId;
    private Action<int> onSelected;

    // --------------------------------------------------------------------
    //  ASSICURA CHE I RIFERIMENTI CI SIANO (AUTO-RICERCA)
    // --------------------------------------------------------------------
    private void EnsureRefs()
    {
        // Se manca uno dei testi, cerchiamo automaticamente nella gerarchia
        if (!playerNameText || !statusText)
        {
            var texts = GetComponentsInChildren<TMP_Text>(true);

            if (texts != null && texts.Length > 0)
            {
                foreach (var t in texts)
                {
                    var low = t.name.ToLower();
                    if (!playerNameText && (low.Contains("name") || low.Contains("nome")))
                        playerNameText = t;

                    if (!statusText && low.Contains("status"))
                        statusText = t;
                }

                // fallback se non trovati
                if (!playerNameText)
                    playerNameText = texts[0];

                if (!statusText && texts.Length > 1)
                    statusText = texts[1];
            }
        }

        // sfondo (se esiste)
        if (!background)
            background = GetComponent<Image>();
    }

    // --------------------------------------------------------------------
    //  CHIAMATO DA PlayerListUI
    // --------------------------------------------------------------------
    public void SetData(string name, bool isAlive, bool hasGun, string statusTextValue,
        int lives, int ammo, bool publicAmmo, bool isLocal, int id, Action<int> selected)
    {
        EnsureRefs();
        playerId = id;
        onSelected = selected;

        if (playerNameText)
            playerNameText.text = isLocal ? $"{name} (Tu)" : name;

        if (statusText)
            statusText.text = statusTextValue;

        if (hpText)
            hpText.text = $"{Mathf.Max(0, lives)} HP";

        if (ammoText)
            ammoText.text = publicAmmo ? $"Ammo {ammo}/5" : "";

        // COLORE SFONDO CELLA (priorità: pistola > morto > vivo)
        if (background)
        {
            if (hasGun)
                background.color = new Color(0.18f, 0.13f, 0.08f, 0.92f);
            else if (!isAlive)
                background.color = new Color(0.18f, 0.08f, 0.08f, 0.92f);
            else
                background.color = new Color(0.10f, 0.13f, 0.16f, 0.88f);
        }
    }

    public void SetSelected(bool selected)
    {
        if (selectedOutline)
            selectedOutline.enabled = selected;
    }

    public void Select()
    {
        onSelected?.Invoke(playerId);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        Select();
    }

    private void OnDestroy()
    {
        onSelected = null;
    }
}