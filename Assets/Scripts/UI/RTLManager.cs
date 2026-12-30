using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using TMPro;
using ArabicSupport;
using System.Collections.Generic;

public class RTLManager : MonoBehaviour
{
    private TMP_Text[] texts;

    // Copia del testo originale (non fixato)
    private readonly Dictionary<TMP_Text, string> originalTexts =
        new Dictionary<TMP_Text, string>();

    void Awake()
    {
        texts = FindObjectsOfType<TMP_Text>(true);

        foreach (var text in texts)
        {
            if (text != null && !originalTexts.ContainsKey(text))
            {
                originalTexts[text] = text.text;
            }
        }
    }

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
        bool isArabic = locale.Identifier.Code.StartsWith("ar");

        foreach (TMP_Text text in texts)
        {
            if (text == null) continue;

            if (isArabic)
                ApplyArabic(text);
            else
                RestoreLTR(text);
        }
    }

    private void ApplyArabic(TMP_Text text)
    {
        if (!text.isRightToLeftText)
        {
            text.isRightToLeftText = true;

            if (originalTexts.TryGetValue(text, out string original))
            {
                text.text = ArabicFixer.Fix(
                    original,
                    showTashkeel: true,
                    useHinduNumbers: false
                );
            }
        }

        text.alignment = TextAlignmentOptions.MidlineRight;
    }

    private void RestoreLTR(TMP_Text text)
    {
        text.isRightToLeftText = false;

        if (originalTexts.TryGetValue(text, out string original))
        {
            text.text = original;
        }

        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.ForceMeshUpdate();
    }
}