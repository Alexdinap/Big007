using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public sealed class SafeAreaFitter : MonoBehaviour
{
    [SerializeField] private bool useLeft = true;
    [SerializeField] private bool useRight = true;
    [SerializeField] private bool useTop = true;
    [SerializeField] private bool useBottom = true;
    [SerializeField] private Vector4 padding = new Vector4(32f, 32f, 32f, 32f);

    private RectTransform rect;
    private Rect lastSafeArea;
    private Vector2Int lastResolution;

    private void Awake()
    {
        rect = transform as RectTransform;
        Apply();
    }

    private void OnEnable()
    {
        Apply();
    }

    private void Update()
    {
        if (lastSafeArea != Screen.safeArea ||
            lastResolution.x != Screen.width ||
            lastResolution.y != Screen.height)
            Apply();
    }

    private void Apply()
    {
        if (!rect)
            rect = transform as RectTransform;

        Rect safeArea = Screen.safeArea;
        lastSafeArea = safeArea;
        lastResolution = new Vector2Int(Screen.width, Screen.height);

        Vector2 anchorMin = safeArea.position;
        Vector2 anchorMax = safeArea.position + safeArea.size;
        anchorMin.x /= Screen.width;
        anchorMin.y /= Screen.height;
        anchorMax.x /= Screen.width;
        anchorMax.y /= Screen.height;

        float left = useLeft ? padding.x / Screen.width : 0f;
        float right = useRight ? padding.y / Screen.width : 0f;
        float bottom = useBottom ? padding.z / Screen.height : 0f;
        float top = useTop ? padding.w / Screen.height : 0f;

        rect.anchorMin = new Vector2(Mathf.Clamp01(anchorMin.x + left), Mathf.Clamp01(anchorMin.y + bottom));
        rect.anchorMax = new Vector2(Mathf.Clamp01(anchorMax.x - right), Mathf.Clamp01(anchorMax.y - top));
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
