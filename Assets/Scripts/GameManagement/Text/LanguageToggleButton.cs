using UnityEngine;
using UnityEngine.UI;

public class LanguageToggleButton : MonoBehaviour
{
    [Header("Imagen de Idioma (Opcional)")]
    public Image targetImage;
    public Sprite spanishSprite;
    public Sprite englishSprite;

    [Header("Respaldo si LocalizationManager aun no cargo (misma key que usas en LocalizationManager)")]
    public string languagePrefKey = "GameLanguage";

    void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
        UpdateSprite();
    }

    void Start()
    {
        UpdateSprite();
    }

    void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
    }

    void HandleLanguageChanged(GameLanguage newLanguage)
    {
        UpdateSprite();
    }

    public void UpdateSprite()
    {
        if (targetImage == null)
            targetImage = GetComponent<Image>();

        if (targetImage == null)
            return;

        bool isEn = false;

        if (LocalizationManager.Instance != null)
            isEn = LocalizationManager.Instance.IsEnglish();
        else
            isEn = PlayerPrefs.GetInt(languagePrefKey, 0) == 1;

        Sprite chosen = isEn ? englishSprite : spanishSprite;

        if (chosen != null)
            targetImage.sprite = chosen;
    }

    public void ToggleLanguage()
    {
        if (LocalizationManager.Instance != null)
            LocalizationManager.Instance.ToggleLanguage();

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.buttonClick, true, 1f);

        UpdateSprite();
    }

    public void SetSpanish()
    {
        if (LocalizationManager.Instance != null)
            LocalizationManager.Instance.SetLanguage(GameLanguage.Spanish);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.buttonClick, true, 1f);

        UpdateSprite();
    }

    public void SetEnglish()
    {
        if (LocalizationManager.Instance != null)
            LocalizationManager.Instance.SetLanguage(GameLanguage.English);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.buttonClick, true, 1f);

        UpdateSprite();
    }
}