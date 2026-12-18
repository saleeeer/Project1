using UnityEngine;
using UnityEngine.UI;

public class LocalizedImage : MonoBehaviour
{
    [Header("Sprites")]
    public Sprite spanishSprite;
    public Sprite englishSprite;

    [Header("Options")]
    public bool setNativeSizeOnChange = false;

    Image uiImage;
    SpriteRenderer spriteRenderer;

    void Awake()
    {
        uiImage = GetComponent<Image>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += HandleLanguageChanged;
        UpdateImage();
    }

    void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= HandleLanguageChanged;
    }

    void HandleLanguageChanged(GameLanguage newLanguage)
    {
        UpdateImage();
    }

    public void UpdateImage()
    {
        if (LocalizationManager.Instance == null)
            return;

        Sprite targetSprite = LocalizationManager.Instance.IsEnglish()
            ? englishSprite
            : spanishSprite;

        if (targetSprite == null)
            return;

        if (uiImage != null)
        {
            uiImage.sprite = targetSprite;
            if (setNativeSizeOnChange)
                uiImage.SetNativeSize();
        }
        else if (spriteRenderer != null)
        {
            spriteRenderer.sprite = targetSprite;
        }
    }
}