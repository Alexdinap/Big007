using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;

public class AmmoUI : MonoBehaviour
{
    public GameObject bulletPrefab;
    public Transform container;
    public TMP_Text ammoText;

    public Color loadedColor = Color.white;
    public Color emptyColor = Color.gray;

    [SerializeField] private List<Image> bulletSlots = new List<Image>();

    void Awake()
    {
        CreateSlots();
    }

    void CreateSlots()
    {
        bulletSlots.RemoveAll(slot => slot == null);

        if (bulletSlots.Count == MatchSettings.maxAmmo)
            return;

        if (bulletSlots.Count > 0)
        {
            Debug.LogError($"AmmoUI: riferimenti slot non validi ({bulletSlots.Count}/{MatchSettings.maxAmmo}).");
            return;
        }

        if (bulletPrefab == null || container == null)
        {
            Debug.LogError("AmmoUI: bulletPrefab o container non assegnato.");
            return;
        }

        for (int i = 0; i < MatchSettings.maxAmmo; i++)
        {
            GameObject obj = Instantiate(bulletPrefab, container);
            RectTransform rect = obj.GetComponent<RectTransform>();
            if (rect)
                rect.sizeDelta = new Vector2(42f, 42f);

            Outline outline = obj.GetComponent<Outline>();
            if (!outline)
                outline = obj.AddComponent<Outline>();

            outline.effectColor = new Color(0.831f, 0.643f, 0.290f, 1f);
            outline.effectDistance = new Vector2(1f, -1f);

            Image img = obj.GetComponent<Image>();
            if (img)
                img.preserveAspect = true;

            if (img)
                bulletSlots.Add(img);
        }
    }

    public void UpdateAmmo(PlayerData player)
    {
        if (player == null)
            return;

        int currentAmmo = Mathf.Clamp(
            player.ammoBase + player.ammoExtra,
            0,
            MatchSettings.maxAmmo);

        if (bulletSlots.Count != MatchSettings.maxAmmo)
        {
            Debug.LogError($"AmmoUI: attesi {MatchSettings.maxAmmo} slot, trovati {bulletSlots.Count}. Munizioni non aggiornate.");
            return;
        }

        for (int i = 0; i < bulletSlots.Count; i++)
        {
            bulletSlots[i].color =
                (i < currentAmmo)
                ? loadedColor
                : emptyColor;
        }

        if (ammoText)
            ammoText.text = $"{currentAmmo}/{MatchSettings.maxAmmo}";
    }
}