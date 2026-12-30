using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Events;

public class TargetItemView : MonoBehaviour
{
    [SerializeField] private TMP_Text label;
    [SerializeField] private Button button;
    [SerializeField] private Image background;

    public void Setup(string targetName, UnityAction onClick)
    {
        if (label) label.text = targetName;
        if (button)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(onClick);
        }
    }
    public void SetSelected(bool isSelected)
    {
        if (background)
            background.color = isSelected ? Color.white : new Color(1, 1, 1, 0); // trasparente
    }
}