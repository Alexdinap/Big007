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
    private Coroutine feedbackCoroutine;
    private Vector3 baseScale;
    private Color baseColor = Color.white;

    public void Setup(PlayerData d)
    {
        data = d;
        baseScale = transform.localScale;
        if (background != null)
            baseColor = background.color;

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

        PlayFeedback(0.16f, 1.14f, new Color(1f, 0.72f, 0.25f, 1f));
    }

    public void PlayHitEffect()
    {
        if (!gameObject.activeInHierarchy)
            return;

        PlayFeedback(0.22f, 0.92f, new Color(0.72f, 0.12f, 0.12f, 1f));
    }

    public void PlayProtectEffect()
    {
        if (!gameObject.activeInHierarchy)
            return;

        PlayFeedback(0.18f, 1.06f, new Color(0.36f, 0.56f, 0.69f, 1f));
    }

    public void PlayClickEffect()
    {
        if (!gameObject.activeInHierarchy)
            return;

        PlayFeedback(0.12f, 1.08f, new Color(1f, 0.85f, 0.25f, 1f));
    }

    private void PlayFeedback(float duration, float scaleBoost, Color flashColor)
    {
        if (feedbackCoroutine != null)
            StopCoroutine(feedbackCoroutine);

        feedbackCoroutine = StartCoroutine(Feedback(duration, scaleBoost, flashColor));
    }

    private System.Collections.IEnumerator Feedback(float duration, float scaleBoost, Color flashColor)
    {
        Vector3 originalScale = baseScale;
        Color originalColor = background != null ? baseColor : Color.white;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float shake = Mathf.Sin(t * Mathf.PI * 8f) * (1f - t) * 7f;
            transform.localScale = originalScale * Mathf.Lerp(scaleBoost, 1f, t);
            transform.localRotation = Quaternion.Euler(0f, 0f, shake);

            if (background != null)
                background.color = Color.Lerp(flashColor, originalColor, t);

            yield return null;
        }

        transform.localScale = originalScale;
        transform.localRotation = Quaternion.identity;
        if (background != null)
            background.color = originalColor;

        feedbackCoroutine = null;
    }
}