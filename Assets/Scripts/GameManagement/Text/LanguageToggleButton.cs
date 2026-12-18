using UnityEngine;

public class LanguageToggleButton : MonoBehaviour
{
    public void ToggleLanguage()
    {
        if (LocalizationManager.Instance != null)
            LocalizationManager.Instance.ToggleLanguage();

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.buttonClick, true, 1f);
    }

    public void SetSpanish()
    {
        if (LocalizationManager.Instance != null)
            LocalizationManager.Instance.SetLanguage(GameLanguage.Spanish);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.buttonClick, true, 1f);
    }

    public void SetEnglish()
    {
        if (LocalizationManager.Instance != null)
            LocalizationManager.Instance.SetLanguage(GameLanguage.English);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.buttonClick, true, 1f);
    }
}