using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class ResolutionToggleUI : MonoBehaviour
{
    [Header("Texto de resolucion (ej: 1920 x 1080)")]
    public TextMeshProUGUI resolutionText;

    [Header("Opcional: si usas imagen por cada resolucion")]
    public Image resolutionImage;
    public Sprite[] resolutionSprites; // Mismo orden que la lista de ResolutionManager

    void OnEnable()
    {
        ResolutionManager.OnResolutionChanged += HandleResolutionChanged;
        UpdateUI();
    }

    void Start()
    {
        UpdateUI();
    }

    void OnDisable()
    {
        ResolutionManager.OnResolutionChanged -= HandleResolutionChanged;
    }

    void HandleResolutionChanged(ResolutionOption option)
    {
        UpdateUI();
    }

    public void NextResolution()
    {
        if (ResolutionManager.Instance != null)
            ResolutionManager.Instance.NextResolution();

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.buttonClick, true, 1f);

        UpdateUI();
    }

    public void PreviousResolution()
    {
        if (ResolutionManager.Instance != null)
            ResolutionManager.Instance.PreviousResolution();

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.buttonClick, true, 1f);

        UpdateUI();
    }

    public void ToggleFullscreen()
    {
        if (ResolutionManager.Instance != null)
            ResolutionManager.Instance.ToggleFullscreen();

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.buttonClick, true, 1f);

        UpdateUI();
    }

    public void UpdateUI()
    {
        if (ResolutionManager.Instance == null)
            return;

        ResolutionOption current = ResolutionManager.Instance.GetCurrentResolution();
        if (current == null)
            return;

        if (resolutionText != null)
            resolutionText.text = current.GetLabel();

        if (resolutionImage != null && resolutionSprites != null && resolutionSprites.Length > 0)
        {
            int idx = ResolutionManager.Instance.resolutions.IndexOf(current);
            if (idx >= 0 && idx < resolutionSprites.Length && resolutionSprites[idx] != null)
                resolutionImage.sprite = resolutionSprites[idx];
        }
    }
}