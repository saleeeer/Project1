using UnityEngine;
using TMPro;

public class DisplayModeUI : MonoBehaviour
{
    public TextMeshProUGUI displayModeText;

    void OnEnable()
    {
        DisplayManager.OnDisplayModeChanged += HandleDisplayModeChanged;
        LocalizationManager.OnLanguageChanged += HandleLanguageChanged;

        UpdateText();
    }

    void OnDisable()
    {
        DisplayManager.OnDisplayModeChanged -= HandleDisplayModeChanged;
        LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
    }

    void HandleDisplayModeChanged(DisplayModeEntry entry)
    {
        UpdateText();
    }

    void HandleLanguageChanged(GameLanguage newLanguage)
    {
        UpdateText();
    }

    public void UpdateText()
    {
        if (displayModeText == null || DisplayManager.Instance == null)
            return;

        DisplayModeEntry entry = DisplayManager.Instance.GetCurrentDisplayMode();
        if (entry != null)
            displayModeText.text = entry.GetLabel();
    }

    void PlayClickSound()
    {
        if (AudioManager.Instance != null && AudioManager.Instance.buttonClick != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.buttonClick);
    }

    public void NextMode()
    {
        PlayClickSound();

        if (DisplayManager.Instance != null)
            DisplayManager.Instance.NextDisplayMode();
    }

    public void PreviousMode()
    {
        PlayClickSound();

        if (DisplayManager.Instance != null)
            DisplayManager.Instance.PreviousDisplayMode();
    }
}