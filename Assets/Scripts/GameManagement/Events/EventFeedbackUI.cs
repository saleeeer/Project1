using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class EventFeedbackUI : MonoBehaviour
{
    [Header("Shake Settings")]
    [Tooltip("Arrastra el Panel/Contenedor HIJO del Canvas, NO el Canvas raiz.")]
    public RectTransform panelToShake;
    public float shakeDuration = 0.30f;
    public float shakeMagnitude = 25f;
    public float shakeFrequency = 65f;

    [Header("Flash Overlay")]
    [Tooltip("Image como ULTIMO hijo del Canvas, con Source Image = Background/UISprite y Raycast Target = false.")]
    public Image flashOverlay;
    [Range(0f, 1f)]
    public float maxFlashAlpha = 0.45f;
    public float flashFadeDuration = 0.5f;

    [Header("Flash Colors")]
    public Color successColor = new Color(0.1f, 1f, 0.25f, 1f);
    public Color failColor = new Color(1f, 0.08f, 0.08f, 1f);

    Coroutine feedbackRoutine;
    Vector2 originalAnchoredPos;
    bool hasCachedPos = false;

    void Awake()
    {
        if (panelToShake != null)
        {
            if (panelToShake.GetComponent<Canvas>() != null)
            {
                Debug.LogWarning("EventFeedbackUI: 'Panel To Shake' tiene un componente Canvas. Arrastra un objeto HIJO del Canvas para que pueda moverse.");
            }

            originalAnchoredPos = panelToShake.anchoredPosition;
            hasCachedPos = true;
        }

        if (flashOverlay != null)
        {
            flashOverlay.gameObject.SetActive(true);
            flashOverlay.transform.SetAsLastSibling();
            Color c = flashOverlay.color;
            c.a = 0f;
            flashOverlay.color = c;
            flashOverlay.raycastTarget = false;
        }
    }

    public void PlaySuccessFeedback()
    {
        if (AudioManager.Instance != null && AudioManager.Instance.eventSuccess != null)
        {
            AudioManager.Instance.PlaySFX(AudioManager.Instance.eventSuccess, true);
        }

        StartFeedback(successColor, true);
    }

    public void PlayFailFeedback()
    {
        if (AudioManager.Instance != null && AudioManager.Instance.eventFail != null)
        {
            AudioManager.Instance.PlaySFX(AudioManager.Instance.eventFail, true);
        }

        StartFeedback(failColor, false);
    }

    void StartFeedback(Color targetColor, bool verticalShake)
    {
        if (feedbackRoutine != null)
            StopCoroutine(feedbackRoutine);

        feedbackRoutine = StartCoroutine(FeedbackRoutine(targetColor, verticalShake));
    }

    IEnumerator FeedbackRoutine(Color targetColor, bool verticalShake)
    {
        if (panelToShake != null && !hasCachedPos)
        {
            originalAnchoredPos = panelToShake.anchoredPosition;
            hasCachedPos = true;
        }

        if (flashOverlay != null)
        {
            flashOverlay.gameObject.SetActive(true);
            flashOverlay.transform.SetAsLastSibling();
        }

        float elapsed = 0f;
        float totalDuration = Mathf.Max(shakeDuration, flashFadeDuration);

        while (elapsed < totalDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            // 1. Shake vertical (exito) u horizontal (fallo)
            if (panelToShake != null)
            {
                if (elapsed < shakeDuration)
                {
                    float progress = elapsed / shakeDuration;
                    float damper = (1f - progress) * (1f - progress);
                    float offset = Mathf.Sin(elapsed * shakeFrequency) * shakeMagnitude * damper;

                    panelToShake.anchoredPosition = verticalShake
                        ? new Vector2(originalAnchoredPos.x, originalAnchoredPos.y + offset)
                        : new Vector2(originalAnchoredPos.x + offset, originalAnchoredPos.y);
                }
                else
                {
                    panelToShake.anchoredPosition = originalAnchoredPos;
                }
            }

            // 2. Flash de color con desvanecimiento suave
            if (flashOverlay != null)
            {
                float alpha = 0f;
                if (elapsed < flashFadeDuration)
                {
                    float t = elapsed / flashFadeDuration;
                    alpha = Mathf.Lerp(maxFlashAlpha, 0f, t * t);
                }

                Color c = targetColor;
                c.a = alpha;
                flashOverlay.color = c;
            }

            yield return null;
        }

        ResetVisuals();
        feedbackRoutine = null;
    }

    void ResetVisuals()
    {
        if (panelToShake != null && hasCachedPos)
            panelToShake.anchoredPosition = originalAnchoredPos;

        if (flashOverlay != null)
        {
            Color c = flashOverlay.color;
            c.a = 0f;
            flashOverlay.color = c;
        }
    }

    void OnDisable()
    {
        if (feedbackRoutine != null)
        {
            StopCoroutine(feedbackRoutine);
            feedbackRoutine = null;
        }

        ResetVisuals();
    }
}