using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System;

public class PlayerUI : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    public TMP_Text nameText;
    public Image background;

    public GameObject gunIcon;
    public GameObject deadOverlay;

    public Action<PlayerData> OnClicked;

    private PlayerData data;

    public void Setup(PlayerData d)
    {
        data = d;

        if (nameText != null)
            nameText.text = d.playerName;

        UpdateStatus(d);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        OnClicked?.Invoke(data);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (background != null)
            background.color = Color.cyan;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (background != null)
            background.color = Color.white;
    }

    public void SetHighlight(bool active)
    {
        if (background != null)
            background.color = active ? Color.yellow : Color.white;
    }

    public void UpdateStatus(PlayerData d)
    {
        if (gunIcon != null)
            gunIcon.SetActive(d.hasGun);

        if (deadOverlay != null)
            deadOverlay.SetActive(!d.isAlive);
    }

    public void PlayShootEffect()
    {
        if (!gameObject.activeInHierarchy)
            return;

        StartCoroutine(ShootAnim());
    }

    System.Collections.IEnumerator ShootAnim()
    {
        Vector3 original = transform.localScale;
        transform.localScale = original * 1.2f;

        yield return new WaitForSeconds(0.1f);

        transform.localScale = original;
    }
}