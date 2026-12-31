using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public sealed class BulletLineUI : MonoBehaviour
{
    [SerializeField] private RectTransform rect;
    [SerializeField] private float duration = 0.2f;

    private Image image;
    private Coroutine activeShot;

    private void Awake()
    {
        if (!rect)
            rect = transform as RectTransform;

        image = GetComponent<Image>();
    }

    public void Shoot(Vector3 start, Vector3 end)
    {
        if (!rect || !image)
            return;

        if (activeShot != null)
            StopCoroutine(activeShot);

        gameObject.SetActive(true);
        activeShot = StartCoroutine(Animate(start, end));
    }

    private IEnumerator Animate(Vector3 start, Vector3 end)
    {
        rect.position = (start + end) * 0.5f;
        rect.right = end - start;
        rect.sizeDelta = new Vector2(rect.sizeDelta.x, Vector3.Distance(start, end));

        float elapsed = 0f;
        Color color = new Color(1f, 0.72f, 0.25f, 1f);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            color.a = Mathf.Clamp01(1f - elapsed / duration);
            image.color = color;
            yield return null;
        }

        gameObject.SetActive(false);
        activeShot = null;
    }
}
