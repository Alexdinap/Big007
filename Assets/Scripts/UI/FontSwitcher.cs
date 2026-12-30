using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using TMPro;

public class FontManager : MonoBehaviour
{
    [Header("Font Assets")]
    public TMP_FontAsset latinFont;
    public TMP_FontAsset arabicFont;
    public TMP_FontAsset asianFont;

    [Header("Testi UI")]
    public TMP_Text[] texts;

    void OnEnable()
    {
        LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
    }

    void OnDisable()
    {
        LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
    }

    void OnLocaleChanged(Locale locale)
    {
        string code = locale.Identifier.Code;
        TMP_FontAsset targetFont = latinFont;

        if (code.StartsWith("ar"))
            targetFont = arabicFont;
        else if (code.StartsWith("ja") || code.StartsWith("zh"))
            targetFont = asianFont;

        foreach (TMP_Text text in texts)
        {
            text.font = targetFont;
        }
    }
}