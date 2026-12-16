using UnityEngine;
using TMPro;
using System.Collections;

public class CreditsUI : MonoBehaviour
{
    public TextMeshProUGUI creditsText;

    [Header("Income Per Tick Text")]
    public TextMeshProUGUI incomeRateText;
    public string incomeSuffix = "/ciclo";
    public Color positiveIncomeColor = new Color(0.45f, 0.95f, 0.85f, 1f);
    public Color zeroIncomeColor = new Color(0.65f, 0.7f, 0.75f, 1f);
    public Color negativeIncomeColor = new Color(1f, 0.45f, 0.45f, 1f);

    [Header("Income Rate Animations")]
    public float rateFlipDuration = 0.36f;
    public float rateSlideOffset = 8f;
    public bool enableIdleHeartbeat = true;
    public float heartbeatSpeed = 2.4f;

    [Header("Sound Feedback")]
    public bool playSoundOnCreditChange = true;
    public bool playSoundOnIncomeRateChange = true;

    [Header("Feedback Settings (Total Credits)")]
    public Color gainColor = new Color(0.3f, 1f, 0.55f, 1f);
    public Color spendColor = new Color(1f, 0.35f, 0.35f, 1f);
    public float punchScale = 1.22f;
    public float animDuration = 0.32f;

    [Header("Floating Delta")]
    public bool showFloatingDelta = true;
    public Vector2 popupOffset = new Vector2(0f, -24f);
    public float popupFloatDistance = 24f;

    int playerEmpire;
    float timer;
    int lastCredits = int.MinValue;
    int lastIncomePerTick = int.MinValue;

    Color baseColor = Color.white;
    Vector3 baseScale = Vector3.one;

    Vector3 baseIncomeScale = Vector3.one;
    Vector2 baseIncomeAnchoredPos = Vector2.zero;
    Color currentIncomeTargetColor = Color.white;

    Coroutine feedbackRoutine;
    Coroutine incomeChangeRoutine;
    Canvas rootCanvas;

    void Awake()
    {
        rootCanvas = GetComponentInParent<Canvas>();
        if (rootCanvas != null)
            rootCanvas = rootCanvas.rootCanvas;

        if (creditsText != null)
        {
            baseColor = creditsText.color;
            baseScale = creditsText.transform.localScale;
        }

        if (incomeRateText != null)
        {
            baseIncomeScale = incomeRateText.transform.localScale;
            baseIncomeAnchoredPos = incomeRateText.rectTransform.anchoredPosition;
            currentIncomeTargetColor = incomeRateText.color;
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

        UpdateIncomeIdleAnimation();

        timer += Time.deltaTime;

        if (timer < 0.25f) return;

        timer = 0f;
        Refresh(false);
    }

    void Refresh(bool isInitial)
    {
        if (creditsText == null) return;

        int credits = GameManager.Instance.GetCredits(playerEmpire);
        creditsText.text = " " + credits;

        if (!isInitial && lastCredits != int.MinValue && credits != lastCredits)
        {
            int delta = credits - lastCredits;
            TriggerFeedback(delta);
        }

        lastCredits = credits;

        RefreshIncomeRate(isInitial);
    }

    void RefreshIncomeRate(bool isInitial)
    {
        if (incomeRateText == null || GameManager.Instance == null)
            return;

        int incomePerTick = GameManager.Instance.GetEmpireIncomePerCycle(playerEmpire);

        string formatted = incomePerTick > 0
            ? $"+{incomePerTick}{incomeSuffix}"
            : $"{incomePerTick}{incomeSuffix}";

        incomeRateText.text = formatted;

        if (incomePerTick > 0)
            currentIncomeTargetColor = positiveIncomeColor;
        else if (incomePerTick < 0)
            currentIncomeTargetColor = negativeIncomeColor;
        else
            currentIncomeTargetColor = zeroIncomeColor;

        if (isInitial || lastIncomePerTick == int.MinValue)
        {
            incomeRateText.color = currentIncomeTargetColor;
        }
        else if (incomePerTick != lastIncomePerTick && gameObject.activeInHierarchy)
        {
            bool increased = incomePerTick > lastIncomePerTick;

            if (playSoundOnIncomeRateChange && AudioManager.Instance != null)
            {
                AudioClip clip = AudioManager.Instance.tooltipOpen != null
                    ? AudioManager.Instance.tooltipOpen
                    : AudioManager.Instance.buttonClick;

                AudioManager.Instance.PlaySFX(clip, true, increased ? 1.28f : 0.78f);
            }

            if (incomeChangeRoutine != null)
                StopCoroutine(incomeChangeRoutine);

            incomeChangeRoutine = StartCoroutine(AnimateIncomeRateChange(increased));
        }

        lastIncomePerTick = incomePerTick;
    }

    void UpdateIncomeIdleAnimation()
    {
        if (!enableIdleHeartbeat || incomeRateText == null || incomeChangeRoutine != null)
            return;

        if (lastIncomePerTick <= 0)
        {
            incomeRateText.color = currentIncomeTargetColor;
            incomeRateText.rectTransform.anchoredPosition = baseIncomeAnchoredPos;
            return;
        }

        float wave = (Mathf.Sin(Time.unscaledTime * heartbeatSpeed) + 1f) * 0.5f;

        Color pulseColor = currentIncomeTargetColor;
        pulseColor.a = Mathf.Lerp(0.68f, 1f, wave);
        incomeRateText.color = pulseColor;

        incomeRateText.rectTransform.anchoredPosition =
            baseIncomeAnchoredPos + new Vector2(0f, Mathf.Lerp(0f, 2.5f, wave));
    }

    IEnumerator AnimateIncomeRateChange(bool increased)
    {
        float duration = Mathf.Max(0.1f, rateFlipDuration);
        float elapsed = 0f;
        float slideDir = increased ? -1f : 1f;
        Color flashHighlight = increased ? Color.white : negativeIncomeColor;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            float flipWave = Mathf.Abs(Mathf.Cos(t * Mathf.PI));
            float scaleY = Mathf.Lerp(0.1f, 1f, flipWave);
            float scaleX = 1f + (Mathf.Sin(t * Mathf.PI) * 0.14f);

            incomeRateText.transform.localScale = new Vector3(
                baseIncomeScale.x * scaleX,
                baseIncomeScale.y * scaleY,
                baseIncomeScale.z
            );

            float slideProgress = 1f - Mathf.Pow(1f - t, 3f);
            float offsetY = Mathf.Lerp(rateSlideOffset * slideDir, 0f, slideProgress);
            incomeRateText.rectTransform.anchoredPosition = baseIncomeAnchoredPos + new Vector2(0f, offsetY);

            float colorCurve = Mathf.Sin(t * Mathf.PI);
            incomeRateText.color = Color.Lerp(currentIncomeTargetColor, flashHighlight, colorCurve * 0.75f);

            yield return null;
        }

        incomeRateText.transform.localScale = baseIncomeScale;
        incomeRateText.rectTransform.anchoredPosition = baseIncomeAnchoredPos;
        incomeRateText.color = currentIncomeTargetColor;
        incomeChangeRoutine = null;
    }

    void TriggerFeedback(int delta)
    {
        if (delta == 0 || !gameObject.activeInHierarchy) return;

        bool isGain = delta > 0;
        Color flashColor = isGain ? gainColor : spendColor;

        if (playSoundOnCreditChange && AudioManager.Instance != null)
        {
            AudioClip clip = AudioManager.Instance.tooltipOpen != null
                ? AudioManager.Instance.tooltipOpen
                : AudioManager.Instance.buttonClick;

            AudioManager.Instance.PlaySFX(clip, false, isGain ? 1.12f : 0.85f);
        }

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
        Transform container = rootCanvas != null ? rootCanvas.transform : selfRect.parent;
        if (container == null) yield break;

        GameObject popupObj = new GameObject("CreditDeltaPopup", typeof(RectTransform));
        popupObj.transform.SetParent(container, false);
        popupObj.transform.SetAsLastSibling();

        RectTransform popupRect = popupObj.GetComponent<RectTransform>();
        popupRect.sizeDelta = new Vector2(
            Mathf.Max(90f, selfRect.rect.width + 30f),
            Mathf.Max(30f, selfRect.rect.height + 10f)
        );

        float canvasScale = rootCanvas != null ? rootCanvas.scaleFactor : 1f;
        Vector3 startWorldPos = selfRect.position + (Vector3)(popupOffset * canvasScale);
        popupRect.position = startWorldPos;

        TextMeshProUGUI popupTmp = popupObj.AddComponent<TextMeshProUGUI>();
        popupTmp.text = delta > 0 ? $"+{delta}" : delta.ToString();
        popupTmp.font = creditsText.font;
        popupTmp.fontSize = Mathf.Max(14f, creditsText.fontSize * 0.82f);
        popupTmp.alignment = TextAlignmentOptions.Center;
        popupTmp.fontStyle = FontStyles.Bold;
        popupTmp.enableWordWrapping = false;
        popupTmp.raycastTarget = false;
        popupTmp.color = color;

        float duration = 0.75f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float ease = 1f - Mathf.Pow(1f - t, 2f);

            popupRect.position = startWorldPos + Vector3.up * (popupFloatDistance * canvasScale * ease);

            Color c = color;
            c.a = 1f - t;
            popupTmp.color = c;

            yield return null;
        }

        Destroy(popupObj);
    }
}