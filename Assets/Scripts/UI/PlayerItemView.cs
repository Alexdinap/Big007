using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerItemView : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private TMP_Text playerNameText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Image background;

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
    public void SetData(string name, bool isAlive, bool hasGun, string statusTextValue)
    {
        EnsureRefs();

        if (playerNameText)
            playerNameText.text = name;

        if (statusText)
            statusText.text = statusTextValue;

        // COLORE SFONDO CELLA (priorità: pistola > morto > vivo)
        if (background)
        {
            if (hasGun)
                background.color = Color.white;          // ha la pistola
            else if (!isAlive)
                background.color = Color.red;         // morto
            else
                background.color = Color.green;        // vivo
        }
    }
}