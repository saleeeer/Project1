using UnityEngine;
using TMPro;
using System.Collections;

public class CreditsUI : MonoBehaviour
{
    public TextMeshProUGUI creditsText;

    [Header("Feedback Settings")]
    public Color gainColor = new Color(0.3f, 1f, 0.55f, 1f);
    public Color spendColor = new Color(1f, 0.35f, 0.35f, 1f);
    public float punchScale = 1.22f;
    public float animDuration = 0.32f;

    [Header("Floating Delta")]
    public bool showFloatingDelta = true;
    public Vector2 popupOffset = new Vector2(0f, -28f);
    public float popupFloatDistance = 24f;

    int playerEmpire;
    float timer;
    int lastCredits = int.MinValue;

    Color baseColor = Color.white;
    Vector3 baseScale = Vector3.one;
    Coroutine feedbackRoutine;

    void Awake()
    {
        if (creditsText != null)
        {
            baseColor = creditsText.color;
            baseScale = creditsText.transform.localScale;
        }
    }

    void Start()
    {
        if (GameManager.Instance == null) return;

        playerEmpire = GameManager.Instance.playerEmpireIndex;
        Refresh(true);
    }

    void Update()
    {
        if (GameManager.Instance == null) return;

        timer += Time.deltaTime;

        if (timer < 0.25f) return;

        timer = 0f;
        Refresh(false);
    }

    void Refresh(bool isInitial)
    {
        if (creditsText == null) return;

        int credits = GameManager.Instance.GetCredits(playerEmpire);
        creditsText.text = "Credits: " + credits;

        if (!isInitial && lastCredits != int.MinValue && credits != lastCredits)
        {
            int delta = credits - lastCredits;
            TriggerFeedback(delta);
        }

        lastCredits = credits;
    }

    void TriggerFeedback(int delta)
    {
        if (delta == 0 || !gameObject.activeInHierarchy) return;

        bool isGain = delta > 0;
        Color flashColor = isGain ? gainColor : spendColor;

        if (feedbackRoutine != null)
            StopCoroutine(feedbackRoutine);

        feedbackRoutine = StartCoroutine(PulseRoutine(flashColor, isGain ? punchScale : 0.9f));

        if (showFloatingDelta)
            StartCoroutine(FloatingDeltaRoutine(delta, flashColor));
    }

    IEnumerator PulseRoutine(Color flashColor, float targetScaleMult)
    {
        float elapsed = 0f;

        while (elapsed < animDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / animDuration);
            float curve = Mathf.Sin(t * Mathf.PI);

            creditsText.transform.localScale = Vector3.Lerp(baseScale, baseScale * targetScaleMult, curve);
            creditsText.color = Color.Lerp(baseColor, flashColor, curve);

            yield return null;
        }

        creditsText.transform.localScale = baseScale;
        creditsText.color = baseColor;
        feedbackRoutine = null;
    }

    IEnumerator FloatingDeltaRoutine(int delta, Color color)
    {
        RectTransform selfRect = creditsText.rectTransform;
        RectTransform parentRect = selfRect.parent as RectTransform;
        if (parentRect == null) yield break;

        GameObject popupObj = new GameObject("CreditDeltaPopup", typeof(RectTransform));
        popupObj.transform.SetParent(parentRect, false);

        RectTransform popupRect = popupObj.GetComponent<RectTransform>();
        popupRect.anchorMin = selfRect.anchorMin;
        popupRect.anchorMax = selfRect.anchorMax;
        popupRect.pivot = selfRect.pivot;
        popupRect.sizeDelta = selfRect.sizeDelta;

        Vector2 startPos = selfRect.anchoredPosition + popupOffset;
        popupRect.anchoredPosition = startPos;

        TextMeshProUGUI popupTmp = popupObj.AddComponent<TextMeshProUGUI>();
        popupTmp.text = delta > 0 ? $"+{delta}" : delta.ToString();
        popupTmp.font = creditsText.font;
        popupTmp.fontSize = Mathf.Max(14f, creditsText.fontSize * 0.78f);
        popupTmp.alignment = creditsText.alignment;
        popupTmp.fontStyle = FontStyles.Bold;
        popupTmp.raycastTarget = false;
        popupTmp.color = color;

        float duration = 0.75f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float ease = 1f - Mathf.Pow(1f - t, 2f);

            popupRect.anchoredPosition = startPos + Vector2.up * (popupFloatDistance * ease);

            Color c = color;
            c.a = 1f - t;
            popupTmp.color = c;

            yield return null;
        }

        Destroy(popupObj);
    }
}