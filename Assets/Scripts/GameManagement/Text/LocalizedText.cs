using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LocalizedText : MonoBehaviour
{
    public string key;

    TextMeshProUGUI tmpText;
    Text uiText;

    void Awake()
    {
        tmpText = GetComponent<TextMeshProUGUI>();
        uiText = GetComponent<Text>();
    }

    void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
        UpdateText();
    }

    void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
    }

    void HandleLanguageChanged(GameLanguage newLanguage)
    {
        UpdateText();
    }

    public void SetKey(string newKey)
    {
        key = newKey;
        UpdateText();
    }

    public void UpdateText()
    {
        if (LocalizationManager.Instance == null || string.IsNullOrEmpty(key))
            return;

        string value = LocalizationManager.Instance.GetText(key);

        if (tmpText != null)
            tmpText.text = value;
        else if (uiText != null)
            uiText.text = value;
    }
}