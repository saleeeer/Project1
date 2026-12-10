using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class EmpireStatsUI : MonoBehaviour
{
    [Header("Stat Texts")]
    public TextMeshProUGUI powerText;
    public TextMeshProUGUI defenseText;
    public TextMeshProUGUI accuracyText;
    public TextMeshProUGUI moraleText;
    public TextMeshProUGUI intelligenceText;

    [Header("Up Arrows (Gain)")]
    public GameObject powerUpArrow;
    public GameObject defenseUpArrow;
    public GameObject accuracyUpArrow;
    public GameObject moraleUpArrow;
    public GameObject intelligenceUpArrow;

    [Header("Down Arrows (Loss)")]
    public GameObject powerDownArrow;
    public GameObject defenseDownArrow;
    public GameObject accuracyDownArrow;
    public GameObject moraleDownArrow;
    public GameObject intelligenceDownArrow;

    [Header("Arrow Feedback Settings")]
    public float arrowDisplayDuration = 2.5f;
    public float arrowAnimDuration = 0.45f;
    public float arrowSlideDistance = 26f;
    public float arrowMaxPunchScale = 1.6f;
    public bool keepArrowBobbing = true;

    [Header("Text Pulse & Color Feedback")]
    public Color gainColor = new Color(0.3f, 1f, 0.55f, 1f);
    public Color lossColor = new Color(1f, 0.35f, 0.35f, 1f);
    public float punchScale = 1.22f;
    public float animDuration = 0.32f;

    [Header("Sound Feedback")]
    public bool playSoundOnStatChange = true;
    public float gainPitch = 1.24f;
    public float lossPitch = 0.82f;
    public float soundCooldown = 0.08f;

    [Header("Floating Delta")]
    public bool showFloatingDelta = true;
    public Vector2 popupOffset = new Vector2(0f, -22f);
    public float popupFloatDistance = 20f;
    public float deltaBatchDelay = 0.35f;

    const float MinVisibleDelta = 0.04f;

    float timer;
    int warmupFrames = 2;
    float lastStatSoundTime = -10f;

    float prevPower;
    float prevDefense;
    float prevAccuracy;
    float prevMorale;
    float prevIntelligence;

    float pendingPowerDelta;
    float pendingDefenseDelta;
    float pendingAccuracyDelta;
    float pendingMoraleDelta;
    float pendingIntelligenceDelta;

    float powerBatchTimer;
    float defenseBatchTimer;
    float accuracyBatchTimer;
    float moraleBatchTimer;
    float intelligenceBatchTimer;

    float powerArrowTimer;
    float defenseArrowTimer;
    float accuracyArrowTimer;
    float moraleArrowTimer;
    float intelligenceArrowTimer;

    Color powerBaseColor = Color.white;
    Color defenseBaseColor = Color.white;
    Color accuracyBaseColor = Color.white;
    Color moraleBaseColor = Color.white;
    Color intelligenceBaseColor = Color.white;

    Vector3 powerBaseScale = Vector3.one;
    Vector3 defenseBaseScale = Vector3.one;
    Vector3 accuracyBaseScale = Vector3.one;
    Vector3 moraleBaseScale = Vector3.one;
    Vector3 intelligenceBaseScale = Vector3.one;

    Coroutine powerPulseRoutine;
    Coroutine defensePulseRoutine;
    Coroutine accuracyPulseRoutine;
    Coroutine moralePulseRoutine;
    Coroutine intelligencePulseRoutine;

    Coroutine powerArrowRoutine;
    Coroutine defenseArrowRoutine;
    Coroutine accuracyArrowRoutine;
    Coroutine moraleArrowRoutine;
    Coroutine intelligenceArrowRoutine;

    struct ArrowBaseTransform
    {
        public bool cached;
        public Vector2 anchoredPos;
        public Vector3 localPos;
        public Vector3 localScale;
        public Quaternion localRot;
    }

    ArrowBaseTransform powerUpBase, powerDownBase;
    ArrowBaseTransform defenseUpBase, defenseDownBase;
    ArrowBaseTransform accuracyUpBase, accuracyDownBase;
    ArrowBaseTransform moraleUpBase, moraleDownBase;
    ArrowBaseTransform intelligenceUpBase, intelligenceDownBase;

    Canvas rootCanvas;

    void Awake()
    {
        rootCanvas = GetComponentInParent<Canvas>();
        if (rootCanvas != null)
            rootCanvas = rootCanvas.rootCanvas;

        ValidateUniqueArrowReferences();

        CacheBaseVisuals(powerText, out powerBaseColor, out powerBaseScale);
        CacheBaseVisuals(defenseText, out defenseBaseColor, out defenseBaseScale);
        CacheBaseVisuals(accuracyText, out accuracyBaseColor, out accuracyBaseScale);
        CacheBaseVisuals(moraleText, out moraleBaseColor, out moraleBaseScale);
        CacheBaseVisuals(intelligenceText, out intelligenceBaseColor, out intelligenceBaseScale);

        CacheArrowBase(powerUpArrow, ref powerUpBase);
        CacheArrowBase(powerDownArrow, ref powerDownBase);
        CacheArrowBase(defenseUpArrow, ref defenseUpBase);
        CacheArrowBase(defenseDownArrow, ref defenseDownBase);
        CacheArrowBase(accuracyUpArrow, ref accuracyUpBase);
        CacheArrowBase(accuracyDownArrow, ref accuracyDownBase);
        CacheArrowBase(moraleUpArrow, ref moraleUpBase);
        CacheArrowBase(moraleDownArrow, ref moraleDownBase);
        CacheArrowBase(intelligenceUpArrow, ref intelligenceUpBase);
        CacheArrowBase(intelligenceDownArrow, ref intelligenceDownBase);
    }

    void ValidateUniqueArrowReferences()
    {
        HashSet<GameObject> seen = new HashSet<GameObject>();
        GameObject[] allArrows =
        {
            powerUpArrow, powerDownArrow,
            defenseUpArrow, defenseDownArrow,
            accuracyUpArrow, accuracyDownArrow,
            moraleUpArrow, moraleDownArrow,
            intelligenceUpArrow, intelligenceDownArrow
        };

        foreach (GameObject arrow in allArrows)
        {
            if (arrow == null) continue;
            if (!seen.Add(arrow))
            {
                Debug.LogWarning($"[EmpireStatsUI] La flecha '{arrow.name}' está asignada en más de un campo del Inspector.", this);
            }
        }
    }

    void CacheBaseVisuals(TextMeshProUGUI tmp, out Color baseCol, out Vector3 baseSc)
    {
        if (tmp != null)
        {
            baseCol = tmp.color;
            baseSc = tmp.transform.localScale;
        }
        else
        {
            baseCol = Color.white;
            baseSc = Vector3.one;
        }
    }

    void CacheArrowBase(GameObject arrow, ref ArrowBaseTransform data)
    {
        if (arrow == null || data.cached)
            return;

        RectTransform rt = arrow.GetComponent<RectTransform>();
        data.anchoredPos = rt != null ? rt.anchoredPosition : Vector2.zero;
        data.localPos = arrow.transform.localPosition;
        data.localScale = arrow.transform.localScale;
        data.localRot = arrow.transform.localRotation;
        data.cached = true;
    }

    void Start()
    {
        HideAllArrows();
    }

    void Update()
    {
        if (GameManager.Instance == null)
            return;

        UpdateArrowTimers();
        UpdateDeltaBatches();

        timer += Time.deltaTime;
        if (timer < 0.25f)
            return;

        timer = 0f;
        Refresh();
    }

    void Refresh()
    {
        EmpireStats stats =
            GameManager.Instance.GetEmpireTotalStats(
                GameManager.Instance.playerEmpireIndex
            );

        if (powerText != null) powerText.text = stats.power.ToString("0.0");
        if (defenseText != null) defenseText.text = stats.defense.ToString("0.0");
        if (accuracyText != null) accuracyText.text = stats.accuracy.ToString("0.0");
        if (moraleText != null) moraleText.text = stats.morale.ToString("0.0");
        if (intelligenceText != null) intelligenceText.text = stats.intelligence.ToString("0.0");

        if (warmupFrames > 0)
        {
            prevPower = stats.power;
            prevDefense = stats.defense;
            prevAccuracy = stats.accuracy;
            prevMorale = stats.morale;
            prevIntelligence = stats.intelligence;
            warmupFrames--;
            return;
        }

        AccumulateStatChange(stats.power, ref prevPower, ref pendingPowerDelta, ref powerBatchTimer);
        AccumulateStatChange(stats.defense, ref prevDefense, ref pendingDefenseDelta, ref defenseBatchTimer);
        AccumulateStatChange(stats.accuracy, ref prevAccuracy, ref pendingAccuracyDelta, ref accuracyBatchTimer);
        AccumulateStatChange(stats.morale, ref prevMorale, ref pendingMoraleDelta, ref moraleBatchTimer);
        AccumulateStatChange(stats.intelligence, ref prevIntelligence, ref pendingIntelligenceDelta, ref intelligenceBatchTimer);
    }

    void AccumulateStatChange(
        float currentValue,
        ref float previousValue,
        ref float pendingDelta,
        ref float batchTimer)
    {
        float diff = currentValue - previousValue;
        previousValue = currentValue;

        if (Mathf.Abs(diff) < 0.0005f)
            return;

        pendingDelta += diff;

        if (batchTimer <= 0f)
            batchTimer = deltaBatchDelay;
    }

    void UpdateDeltaBatches()
    {
        TickDeltaBatch(ref pendingPowerDelta, ref powerBatchTimer, powerText, powerBaseColor, powerBaseScale, ref powerPulseRoutine, powerUpArrow, powerDownArrow, ref powerUpBase, ref powerDownBase, ref powerArrowRoutine, ref powerArrowTimer);
        TickDeltaBatch(ref pendingDefenseDelta, ref defenseBatchTimer, defenseText, defenseBaseColor, defenseBaseScale, ref defensePulseRoutine, defenseUpArrow, defenseDownArrow, ref defenseUpBase, ref defenseDownBase, ref defenseArrowRoutine, ref defenseArrowTimer);
        TickDeltaBatch(ref pendingAccuracyDelta, ref accuracyBatchTimer, accuracyText, accuracyBaseColor, accuracyBaseScale, ref accuracyPulseRoutine, accuracyUpArrow, accuracyDownArrow, ref accuracyUpBase, ref accuracyDownBase, ref accuracyArrowRoutine, ref accuracyArrowTimer);
        TickDeltaBatch(ref pendingMoraleDelta, ref moraleBatchTimer, moraleText, moraleBaseColor, moraleBaseScale, ref moralePulseRoutine, moraleUpArrow, moraleDownArrow, ref moraleUpBase, ref moraleDownBase, ref moraleArrowRoutine, ref moraleArrowTimer);
        TickDeltaBatch(ref pendingIntelligenceDelta, ref intelligenceBatchTimer, intelligenceText, intelligenceBaseColor, intelligenceBaseScale, ref intelligencePulseRoutine, intelligenceUpArrow, intelligenceDownArrow, ref intelligenceUpBase, ref intelligenceDownBase, ref intelligenceArrowRoutine, ref intelligenceArrowTimer);
    }

    void TickDeltaBatch(
        ref float pendingDelta,
        ref float batchTimer,
        TextMeshProUGUI statText,
        Color baseColor,
        Vector3 baseScale,
        ref Coroutine pulseRoutine,
        GameObject upArrow,
        GameObject downArrow,
        ref ArrowBaseTransform upBase,
        ref ArrowBaseTransform downBase,
        ref Coroutine arrowRoutine,
        ref float hideTimer)
    {
        if (batchTimer <= 0f)
            return;

        batchTimer -= Time.deltaTime;
        if (batchTimer > 0f)
            return;

        if (Mathf.Abs(pendingDelta) < MinVisibleDelta)
        {
            if (Mathf.Abs(pendingDelta) < 0.005f)
                pendingDelta = 0f;
            else
                batchTimer = deltaBatchDelay;
            return;
        }

        float displayDelta = pendingDelta;
        pendingDelta = 0f;

        bool increased = displayDelta > 0f;
        Color flashColor = increased ? gainColor : lossColor;

        PlayStatChangeSound(increased);

        ShowDirectionArrow(
            increased,
            upArrow,
            downArrow,
            ref upBase,
            ref downBase,
            ref arrowRoutine,
            ref hideTimer
        );

        if (statText == null || !gameObject.activeInHierarchy)
            return;

        if (pulseRoutine != null)
            StopCoroutine(pulseRoutine);

        pulseRoutine = StartCoroutine(
            PulseRoutine(statText, baseColor, baseScale, flashColor, increased ? punchScale : 0.9f)
        );

        if (showFloatingDelta)
            StartCoroutine(FloatingDeltaRoutine(statText, displayDelta, flashColor));
    }

    void PlayStatChangeSound(bool increased)
    {
        if (!playSoundOnStatChange || AudioManager.Instance == null)
            return;

        if (Time.unscaledTime - lastStatSoundTime < soundCooldown)
            return;

        lastStatSoundTime = Time.unscaledTime;

        AudioClip clip = AudioManager.Instance.tooltipOpen != null
            ? AudioManager.Instance.tooltipOpen
            : AudioManager.Instance.buttonClick;

        AudioManager.Instance.PlaySFX(clip, true, increased ? gainPitch : lossPitch);
    }

    void ShowDirectionArrow(
        bool increased,
        GameObject upArrow,
        GameObject downArrow,
        ref ArrowBaseTransform upBase,
        ref ArrowBaseTransform downBase,
        ref Coroutine arrowRoutine,
        ref float hideTimer)
    {
        bool wasVisible = increased
            ? (upArrow != null && upArrow.activeSelf)
            : (downArrow != null && downArrow.activeSelf);

        hideTimer = arrowDisplayDuration;

        if (increased)
        {
            if (downArrow != null)
            {
                if (!wasVisible && arrowRoutine != null) StopCoroutine(arrowRoutine);
                downArrow.SetActive(false);
            }
            if (upArrow != null)
            {
                CacheArrowBase(upArrow, ref upBase);
                upArrow.SetActive(true);

                if (!wasVisible && gameObject.activeInHierarchy)
                {
                    if (arrowRoutine != null) StopCoroutine(arrowRoutine);
                    arrowRoutine = StartCoroutine(AnimateUpArrowRoutine(upArrow, upBase));
                }
            }
        }
        else
        {
            if (upArrow != null)
            {
                if (!wasVisible && arrowRoutine != null) StopCoroutine(arrowRoutine);
                upArrow.SetActive(false);
            }
            if (downArrow != null)
            {
                CacheArrowBase(downArrow, ref downBase);
                downArrow.SetActive(true);

                if (!wasVisible && gameObject.activeInHierarchy)
                {
                    if (arrowRoutine != null) StopCoroutine(arrowRoutine);
                    arrowRoutine = StartCoroutine(AnimateDownArrowRoutine(downArrow, downBase));
                }
            }
        }
    }

    IEnumerator AnimateUpArrowRoutine(GameObject arrow, ArrowBaseTransform baseData)
    {
        RectTransform rt = arrow.GetComponent<RectTransform>();
        Graphic graphic = arrow.GetComponent<Graphic>();
        Color origColor = graphic != null ? graphic.color : Color.white;
        WaitForEndOfFrame endOfFrame = new WaitForEndOfFrame();

        float elapsed = 0f;
        while (elapsed < arrowAnimDuration)
        {
            if (arrow == null || !arrow.activeInHierarchy) yield break;

            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / arrowAnimDuration);

            float c1 = 2.6f;
            float c3 = c1 + 1f;
            float back = 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);

            float yOffset = Mathf.LerpUnclamped(-arrowSlideDistance, 0f, back);

            Vector3 scaleVec;
            if (t < 0.55f)
            {
                float p = t / 0.55f;
                float xScale = Mathf.Lerp(0.3f, arrowMaxPunchScale * 0.92f, p);
                float yScale = Mathf.Lerp(0.15f, arrowMaxPunchScale * 1.15f, p);
                scaleVec = new Vector3(xScale, yScale, 1f);
            }
            else
            {
                float p = (t - 0.55f) / 0.45f;
                float xScale = Mathf.Lerp(arrowMaxPunchScale * 0.92f, 1f, p);
                float yScale = Mathf.Lerp(arrowMaxPunchScale * 1.15f, 1f, p);
                scaleVec = new Vector3(xScale, yScale, 1f);
            }

            float rotZ = Mathf.Sin(t * Mathf.PI * 2f) * 10f * (1f - t);

            yield return endOfFrame;

            if (arrow == null || !arrow.activeInHierarchy) yield break;
            SetArrowOffset(arrow, rt, baseData, 0f, yOffset);
            arrow.transform.localScale = Vector3.Scale(baseData.localScale, scaleVec);
            arrow.transform.localRotation = baseData.localRot * Quaternion.Euler(0f, 0f, rotZ);

            if (graphic != null)
            {
                Color c = origColor;
                c.a = Mathf.Clamp01(t * 3.5f) * origColor.a;
                graphic.color = c;
            }
        }

        ResetArrowVisuals(arrow, rt, graphic, origColor, baseData);

        float bobTime = 0f;
        while (keepArrowBobbing && arrow != null && arrow.activeInHierarchy)
        {
            bobTime += Time.unscaledDeltaTime * 6.5f;
            float wave = Mathf.Abs(Mathf.Sin(bobTime));
            float yBob = wave * (arrowSlideDistance * 0.45f);
            float pulse = 1f + wave * 0.25f;

            yield return endOfFrame;

            if (arrow == null || !arrow.activeInHierarchy) yield break;
            SetArrowOffset(arrow, rt, baseData, 0f, yBob);
            arrow.transform.localScale = baseData.localScale * pulse;
        }

        ResetArrowVisuals(arrow, rt, graphic, origColor, baseData);
    }

    IEnumerator AnimateDownArrowRoutine(GameObject arrow, ArrowBaseTransform baseData)
    {
        RectTransform rt = arrow.GetComponent<RectTransform>();
        Graphic graphic = arrow.GetComponent<Graphic>();
        Color origColor = graphic != null ? graphic.color : Color.white;
        WaitForEndOfFrame endOfFrame = new WaitForEndOfFrame();

        float elapsed = 0f;
        while (elapsed < arrowAnimDuration)
        {
            if (arrow == null || !arrow.activeInHierarchy) yield break;

            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / arrowAnimDuration);

            float xOffset = 0f;
            float yOffset;
            Vector3 scaleVec;
            float rotZ = 0f;

            if (t < 0.5f)
            {
                float fallT = t / 0.5f;
                float easeIn = fallT * fallT * fallT;
                yOffset = Mathf.Lerp(arrowSlideDistance, 0f, easeIn);
                scaleVec = new Vector3(
                    Mathf.Lerp(1.4f, 0.85f, easeIn),
                    Mathf.Lerp(1.55f, 1.25f, easeIn),
                    1f
                );
            }
            else if (t < 0.78f)
            {
                float impactT = (t - 0.5f) / 0.28f;
                float squash = Mathf.Sin(impactT * Mathf.PI);
                yOffset = -9f * squash;
                scaleVec = new Vector3(1f + 0.42f * squash, 1f - 0.34f * squash, 1f);
                xOffset = Mathf.Sin(impactT * Mathf.PI * 3f) * 4.5f;
                rotZ = Mathf.Sin(impactT * Mathf.PI * 2f) * 12f;
            }
            else
            {
                float settleT = (t - 0.78f) / 0.22f;
                float bounce = Mathf.Sin(settleT * Mathf.PI);
                yOffset = -3.5f * bounce;
                scaleVec = new Vector3(1f - 0.1f * bounce, 1f + 0.14f * bounce, 1f);
            }

            yield return endOfFrame;

            if (arrow == null || !arrow.activeInHierarchy) yield break;
            SetArrowOffset(arrow, rt, baseData, xOffset, yOffset);
            arrow.transform.localScale = Vector3.Scale(baseData.localScale, scaleVec);
            arrow.transform.localRotation = baseData.localRot * Quaternion.Euler(0f, 0f, rotZ);

            if (graphic != null)
            {
                Color c = origColor;
                c.a = Mathf.Clamp01(t * 3.5f) * origColor.a;
                graphic.color = c;
            }
        }

        ResetArrowVisuals(arrow, rt, graphic, origColor, baseData);

        float bobTime = 0f;
        while (keepArrowBobbing && arrow != null && arrow.activeInHierarchy)
        {
            bobTime += Time.unscaledDeltaTime * 6.5f;
            float wave = Mathf.Abs(Mathf.Sin(bobTime));
            float yBob = -wave * (arrowSlideDistance * 0.45f);
            float pulse = 1f + wave * 0.25f;

            yield return endOfFrame;

            if (arrow == null || !arrow.activeInHierarchy) yield break;
            SetArrowOffset(arrow, rt, baseData, 0f, yBob);
            arrow.transform.localScale = baseData.localScale * pulse;
        }

        ResetArrowVisuals(arrow, rt, graphic, origColor, baseData);
    }

    void SetArrowOffset(GameObject arrow, RectTransform rt, ArrowBaseTransform baseData, float xOffset, float yOffset)
    {
        if (rt != null)
            rt.anchoredPosition = baseData.anchoredPos + new Vector2(xOffset, yOffset);
        else
            arrow.transform.localPosition = baseData.localPos + new Vector3(xOffset, yOffset, 0f);
    }

    void ResetArrowVisuals(
        GameObject arrow,
        RectTransform rt,
        Graphic graphic,
        Color origColor,
        ArrowBaseTransform baseData)
    {
        if (arrow == null) return;

        if (rt != null)
            rt.anchoredPosition = baseData.anchoredPos;
        else
            arrow.transform.localPosition = baseData.localPos;

        arrow.transform.localScale = baseData.localScale;
        arrow.transform.localRotation = baseData.localRot;

        if (graphic != null)
            graphic.color = origColor;
    }

    IEnumerator PulseRoutine(
        TextMeshProUGUI targetText,
        Color baseColor,
        Vector3 baseScale,
        Color flashColor,
        float targetScaleMult)
    {
        float elapsed = 0f;

        while (elapsed < animDuration)
        {
            if (targetText == null)
                yield break;

            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / animDuration);
            float curve = Mathf.Sin(t * Mathf.PI);

            targetText.transform.localScale = Vector3.Lerp(baseScale, baseScale * targetScaleMult, curve);
            targetText.color = Color.Lerp(baseColor, flashColor, curve);

            yield return null;
        }

        if (targetText != null)
        {
            targetText.transform.localScale = baseScale;
            targetText.color = baseColor;
        }
    }

    IEnumerator FloatingDeltaRoutine(TextMeshProUGUI sourceText, float delta, Color color)
    {
        RectTransform selfRect = sourceText.rectTransform;
        Transform container = rootCanvas != null ? rootCanvas.transform : selfRect.parent;
        if (container == null)
            yield break;

        GameObject popupObj = new GameObject("StatDeltaPopup", typeof(RectTransform));
        popupObj.transform.SetParent(container, false);
        popupObj.transform.SetAsLastSibling();

        RectTransform popupRect = popupObj.GetComponent<RectTransform>();
        popupRect.sizeDelta = new Vector2(Mathf.Max(90f, selfRect.rect.width + 30f), Mathf.Max(30f, selfRect.rect.height + 10f));

        float canvasScale = rootCanvas != null ? rootCanvas.scaleFactor : 1f;
        Vector3 startWorldPos = selfRect.position + (Vector3)(popupOffset * canvasScale);
        popupRect.position = startWorldPos;

        TextMeshProUGUI popupTmp = popupObj.AddComponent<TextMeshProUGUI>();
        string formatted = Mathf.Abs(delta).ToString("0.0");
        popupTmp.text = delta > 0f ? $"+{formatted}" : $"-{formatted}";
        popupTmp.font = sourceText.font;
        popupTmp.fontSize = Mathf.Max(14f, sourceText.fontSize * 0.82f);
        popupTmp.alignment = TextAlignmentOptions.Center;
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

            popupRect.position = startWorldPos + Vector3.up * (popupFloatDistance * canvasScale * ease);

            Color c = color;
            c.a = 1f - t;
            popupTmp.color = c;

            yield return null;
        }

        Destroy(popupObj);
    }

    void UpdateArrowTimers()
    {
        TickArrowTimer(ref powerArrowTimer, powerUpArrow, powerDownArrow, powerUpBase, powerDownBase);
        TickArrowTimer(ref defenseArrowTimer, defenseUpArrow, defenseDownArrow, defenseUpBase, defenseDownBase);
        TickArrowTimer(ref accuracyArrowTimer, accuracyUpArrow, accuracyDownArrow, accuracyUpBase, accuracyDownBase);
        TickArrowTimer(ref moraleArrowTimer, moraleUpArrow, moraleDownArrow, moraleUpBase, moraleDownBase);
        TickArrowTimer(ref intelligenceArrowTimer, intelligenceUpArrow, intelligenceDownArrow, intelligenceUpBase, intelligenceDownBase);
    }

    void TickArrowTimer(
        ref float hideTimer,
        GameObject upArrow,
        GameObject downArrow,
        ArrowBaseTransform upBase,
        ArrowBaseTransform downBase)
    {
        if (hideTimer <= 0f)
            return;

        hideTimer -= Time.deltaTime;
        if (hideTimer <= 0f)
        {
            if (upArrow != null)
            {
                ResetArrowVisuals(upArrow, upArrow.GetComponent<RectTransform>(), upArrow.GetComponent<Graphic>(), upArrow.GetComponent<Graphic>() != null ? upArrow.GetComponent<Graphic>().color : Color.white, upBase);
                upArrow.SetActive(false);
            }
            if (downArrow != null)
            {
                ResetArrowVisuals(downArrow, downArrow.GetComponent<RectTransform>(), downArrow.GetComponent<Graphic>(), downArrow.GetComponent<Graphic>() != null ? downArrow.GetComponent<Graphic>().color : Color.white, downBase);
                downArrow.SetActive(false);
            }
        }
    }

    void HideAllArrows()
    {
        if (powerUpArrow != null) powerUpArrow.SetActive(false);
        if (powerDownArrow != null) powerDownArrow.SetActive(false);

        if (defenseUpArrow != null) defenseUpArrow.SetActive(false);
        if (defenseDownArrow != null) defenseDownArrow.SetActive(false);

        if (accuracyUpArrow != null) accuracyUpArrow.SetActive(false);
        if (accuracyDownArrow != null) accuracyDownArrow.SetActive(false);

        if (moraleUpArrow != null) moraleUpArrow.SetActive(false);
        if (moraleDownArrow != null) moraleDownArrow.SetActive(false);

        if (intelligenceUpArrow != null) intelligenceUpArrow.SetActive(false);
        if (intelligenceDownArrow != null) intelligenceDownArrow.SetActive(false);
    }
}