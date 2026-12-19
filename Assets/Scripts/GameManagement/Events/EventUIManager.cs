using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;

public class EventUIManager : MonoBehaviour
{
    public static EventUIManager Instance;

    public event Action<bool> OnEventResolved;
    public event Action OnEventClosed;

    [Header("Panel")]
    public GameObject eventPanel;

    [Header("Hologram / Virtual Screen Effect")]
    public float openDuration = 0.25f;
    public bool enableFlicker = true;
    public bool enableTextReveal = true;
    public Color hologramTextColor = Color.white;
    public Color suspenseTextColor = new Color(1f, 0.85f, 0.35f, 1f); // Amarillo suspenso
    public Color successTextColor = new Color(0.29f, 0.87f, 0.50f, 1f);  // Verde (#4ADE80)
    public Color failTextColor = new Color(1f, 0.25f, 0.25f, 1f);        // Rojo
    public string planetHighlightHex = "#38BDF8";                         // Celeste

    [Header("Probability & Suspense Settings")]
    [Range(0f, 0.5f)]
    [Tooltip("Chance minima de victoria aunque tus stats esten muy por debajo (ej. 0.05 = 5%).")]
    public float minWinChance = 0.05f;
    [Range(0.5f, 3f)]
    [Tooltip("Curva de caida: 1 = lineal, >1 = castiga mas cuanto mas lejos estes del requisito.")]
    public float chanceExponent = 1.25f;
    [Tooltip("Duracion del temblor lento antes de revelar una opcion con riesgo.")]
    public float riskySuspenseDuration = 1.15f;

    [Header("Map Context Highlight")]
    public bool pulseTargetPlanet = true;
    public Color targetHighlightColor = new Color(1f, 0.45f, 0.5f, 1f);

    [Header("Texts")]
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI descriptionText;
    public TextMeshProUGUI resultText;

    [Header("Choices")]
    public Transform choicesParent;
    public GameObject choiceButtonPrefab;

    EventFeedbackUI eventFeedback;
    StoryEventData currentEvent;
    PlanetData currentTargetPlanet;
    bool choiceResolved = false;

    RectTransform panelRect;
    CanvasGroup canvasGroup;
    Vector3 baseScale = Vector3.one;
    Coroutine openRoutine;
    Coroutine planetPulseRoutine;
    Coroutine resolveRoutine;

    public bool IsEventOpen => eventPanel != null && eventPanel.activeSelf;
    public PlanetData CurrentTargetPlanet => currentTargetPlanet;

    bool IsEnglish()
    {
        return LocalizationManager.Instance != null && LocalizationManager.Instance.IsEnglish();
    }

    string TranslateIfKey(string raw)
    {
        if (string.IsNullOrEmpty(raw) || LocalizationManager.Instance == null)
            return raw;

        return LocalizationManager.Instance.GetText(raw, raw, raw);
    }

    void Awake()
    {
        Instance = this;
        eventFeedback = GetComponent<EventFeedbackUI>();

        SetAllEventTextsColor(hologramTextColor);

        if (eventPanel != null)
        {
            panelRect = eventPanel.GetComponent<RectTransform>();
            if (panelRect != null)
            {
                baseScale = panelRect.localScale;
                CenterPivotWithoutMoving(panelRect);
            }

            canvasGroup = eventPanel.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
                canvasGroup = eventPanel.AddComponent<CanvasGroup>();

            eventPanel.SetActive(false);
        }
    }

    public void ApplyHologramEffect(TMP_Text targetText)
    {
        ApplyHologramEffect(targetText, hologramTextColor);
    }

    public void ApplyHologramEffect(TMP_Text targetText, Color color)
    {
        if (targetText == null)
            return;

        targetText.color = color;

        if (targetText.fontMaterial != null)
        {
            if (targetText.fontMaterial.HasProperty(ShaderUtilities.ID_OutlineColor))
            {
                Color outline = (color == hologramTextColor)
                    ? new Color(0f, 0f, 0f, 0.85f)
                    : new Color(color.r * 0.45f, color.g * 0.45f, color.b * 0.45f, 0.9f);
                targetText.fontMaterial.SetColor(ShaderUtilities.ID_OutlineColor, outline);
            }

            if (targetText.fontMaterial.HasProperty(ShaderUtilities.ID_GlowColor))
            {
                Color glow = (color == hologramTextColor)
                    ? new Color(1f, 1f, 1f, 0.15f)
                    : new Color(color.r, color.g, color.b, 0.35f);
                targetText.fontMaterial.SetColor(ShaderUtilities.ID_GlowColor, glow);
            }
        }

        HologramTextEffect holo = targetText.GetComponent<HologramTextEffect>();
        if (holo == null)
            holo = targetText.gameObject.AddComponent<HologramTextEffect>();

        holo.hologramColor = color;
    }

    void SetAllEventTextsColor(Color color)
    {
        ApplyHologramEffect(titleText, color);
        ApplyHologramEffect(descriptionText, color);
        ApplyHologramEffect(resultText, color);

        if (choicesParent != null)
        {
            foreach (EventChoiceButton btn in choicesParent.GetComponentsInChildren<EventChoiceButton>(true))
            {
                if (btn == null) continue;

                if (btn.buttonText != null)
                    ApplyHologramEffect(btn.buttonText, color);

                Image btnImg = btn.GetComponent<Image>();
                if (btnImg != null)
                    btnImg.color = color;
            }
        }
    }

    void CenterPivotWithoutMoving(RectTransform rect)
    {
        Vector2 targetPivot = new Vector2(0.5f, 0.5f);
        Vector2 deltaPivot = targetPivot - rect.pivot;
        Vector3 deltaPosition = new Vector3(
            deltaPivot.x * rect.rect.width * rect.localScale.x,
            deltaPivot.y * rect.rect.height * rect.localScale.y,
            0f
        );

        rect.pivot = targetPivot;
        rect.localPosition += deltaPosition;
    }

    public float GetChoiceRequirementMultiplier(EventChoiceData choice)
    {
        if (choice == null || !choice.scaleWithEmpireSize || GameManager.Instance == null)
            return 1f;

        int player = GameManager.Instance.playerEmpireIndex;
        int planetCount = GameManager.Instance.GetEmpirePlanetCount(player);
        int extraPlanets = Mathf.Max(0, planetCount - 1);

        float growth = Mathf.Min(choice.requirementGrowthPerPlanet, 0.08f);
        return Mathf.Min(1.75f, 1f + (extraPlanets * growth));
    }

    public float CalculateChoiceWinChance(EventChoiceData choice)
    {
        if (choice == null || GameManager.Instance == null)
            return 1f;

        int player = GameManager.Instance.playerEmpireIndex;
        EmpireStats totalStats = GameManager.Instance.GetEmpireTotalStats(player);
        float reqMult = GetChoiceRequirementMultiplier(choice);

        float combinedRatio = 1f;
        bool hasAnyDeficit = false;

        EvaluateStatRatio(totalStats.power, choice.requiredPower * reqMult, ref combinedRatio, ref hasAnyDeficit);
        EvaluateStatRatio(totalStats.defense, choice.requiredDefense * reqMult, ref combinedRatio, ref hasAnyDeficit);
        EvaluateStatRatio(totalStats.accuracy, choice.requiredAccuracy * reqMult, ref combinedRatio, ref hasAnyDeficit);
        EvaluateStatRatio(totalStats.intelligence, choice.requiredIntelligence * reqMult, ref combinedRatio, ref hasAnyDeficit);
        EvaluateStatRatio(totalStats.morale, choice.requiredMorale * reqMult, ref combinedRatio, ref hasAnyDeficit);

        if (!hasAnyDeficit)
            return 1f;

        float curvedChance = Mathf.Pow(Mathf.Clamp01(combinedRatio), chanceExponent);
        return Mathf.Clamp(curvedChance, minWinChance, 0.99f);
    }

    void EvaluateStatRatio(float currentStat, float requiredStat, ref float combinedRatio, ref bool hasAnyDeficit)
    {
        if (requiredStat <= 0f)
            return;

        if (currentStat < requiredStat)
        {
            hasAnyDeficit = true;
            float ratio = Mathf.Clamp01(Mathf.Max(0f, currentStat) / requiredStat);
            combinedRatio *= ratio;
        }
    }

    public string FormatEventText(string rawText)
    {
        if (string.IsNullOrEmpty(rawText) || currentTargetPlanet == null)
            return rawText;

        string coloredName = $"<color={planetHighlightHex}>{currentTargetPlanet.GetDisplayName()}</color>";
        string formatted = rawText.Replace("{PLANET}", coloredName);

        formatted = Regex.Replace(formatted, @"uno de tus planetas", coloredName, RegexOptions.IgnoreCase);
        formatted = Regex.Replace(formatted, @"tu planeta", coloredName, RegexOptions.IgnoreCase);
        formatted = Regex.Replace(formatted, @"one of your planets", coloredName, RegexOptions.IgnoreCase);
        formatted = Regex.Replace(formatted, @"your planet", coloredName, RegexOptions.IgnoreCase);

        return formatted;
    }

    public void ShowEvent(StoryEventData data, PlanetData preferredTargetPlanet = null)
    {
        currentEvent = data;
        choiceResolved = false;

        if (GameManager.Instance != null)
        {
            int player = GameManager.Instance.playerEmpireIndex;
            if (preferredTargetPlanet != null && preferredTargetPlanet.ownerEmpireIndex == player)
                currentTargetPlanet = preferredTargetPlanet;
            else
                currentTargetPlanet = GameManager.Instance.GetEventTargetPlanet(player);
        }
        else
        {
            currentTargetPlanet = null;
        }

        eventPanel.SetActive(true);

        titleText.text = FormatEventText(TranslateIfKey(data.GetTitle()));
        descriptionText.text = FormatEventText(TranslateIfKey(data.GetDescription()));
        resultText.text = "";

        ClearChoices();

        foreach (EventChoiceData choice in data.choices)
        {
            GameObject obj = Instantiate(choiceButtonPrefab, choicesParent);

            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.localScale = Vector3.one;
            rt.sizeDelta = new Vector2(500, 80);

            EventChoiceButton button = obj.GetComponent<EventChoiceButton>();
            button.Setup(choice);
        }

        SetAllEventTextsColor(hologramTextColor);

        Time.timeScale = 0f;

        if (openRoutine != null)
            StopCoroutine(openRoutine);

        openRoutine = StartCoroutine(PlayHorizontalVirtualScreenOpen());

        StartTargetPlanetPulse();
    }

    void StartTargetPlanetPulse()
    {
        StopTargetPlanetPulse();

        if (pulseTargetPlanet && currentTargetPlanet != null)
            planetPulseRoutine = StartCoroutine(PulsePlanetRoutine(currentTargetPlanet));
    }

    void StopTargetPlanetPulse()
    {
        if (planetPulseRoutine != null)
        {
            StopCoroutine(planetPulseRoutine);
            planetPulseRoutine = null;
        }
    }

    IEnumerator PulsePlanetRoutine(PlanetData planet)
    {
        Transform t = planet.transform;
        Vector3 originalScale = t.localScale;
        SpriteRenderer sr = planet.GetComponent<SpriteRenderer>();
        Color originalColor = sr != null ? sr.color : Color.white;

        float elapsed = 0f;
        while (IsEventOpen && planet != null)
        {
            elapsed += Time.unscaledDeltaTime;
            float wave = (Mathf.Sin(elapsed * 6f) + 1f) * 0.5f;

            t.localScale = originalScale * Mathf.Lerp(1f, 1.22f, wave);

            if (sr != null)
                sr.color = Color.Lerp(originalColor, targetHighlightColor, wave * 0.75f);

            yield return null;
        }

        if (t != null)
            t.localScale = originalScale;

        if (sr != null)
            sr.color = planet != null && planet.ownerEmpireIndex == -1 ? Color.white : originalColor;
    }

    IEnumerator PlayHorizontalVirtualScreenOpen()
    {
        float duration = Mathf.Max(0.05f, openDuration);
        float elapsed = 0f;

        if (canvasGroup != null)
        {
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = true;
        }

        if (enableTextReveal)
        {
            if (titleText != null) titleText.maxVisibleCharacters = 0;
            if (descriptionText != null) descriptionText.maxVisibleCharacters = 0;
        }

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            float multX;
            float multY;

            if (t < 0.35f)
            {
                float p = t / 0.35f;
                multX = 0.01f;
                multY = Mathf.Lerp(0.05f, 1.03f, p);
            }
            else
            {
                float p = (t - 0.35f) / 0.65f;
                float easeOut = 1f - Mathf.Pow(1f - p, 3f);
                multX = Mathf.Lerp(0.01f, 1f, easeOut);
                multY = Mathf.Lerp(1.03f, 1f, easeOut);
            }

            if (panelRect != null)
            {
                panelRect.localScale = new Vector3(
                    baseScale.x * multX,
                    baseScale.y * multY,
                    baseScale.z
                );
            }

            if (canvasGroup != null)
            {
                if (enableFlicker && t < 0.45f)
                {
                    float flicker = Mathf.Sin(t * 75f) > 0f ? 0.95f : 0.35f;
                    canvasGroup.alpha = flicker;
                }
                else
                {
                    canvasGroup.alpha = Mathf.Lerp(0.75f, 1f, t);
                }
            }

            if (enableTextReveal)
            {
                RevealCharacters(titleText, t);
                RevealCharacters(descriptionText, t);
            }

            yield return null;
        }

        if (panelRect != null)
            panelRect.localScale = baseScale;

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 1f;
            canvasGroup.interactable = true;
        }

        if (enableTextReveal)
        {
            ResetVisibleCharacters(titleText);
            ResetVisibleCharacters(descriptionText);
        }

        openRoutine = null;
    }

    void RevealCharacters(TextMeshProUGUI tmp, float normalizedTime)
    {
        if (tmp == null)
            return;

        tmp.ForceMeshUpdate();
        int total = tmp.textInfo.characterCount;
        tmp.maxVisibleCharacters = Mathf.Clamp(Mathf.CeilToInt(total * normalizedTime), 0, total);
    }

    void ResetVisibleCharacters(TextMeshProUGUI tmp)
    {
        if (tmp != null)
            tmp.maxVisibleCharacters = int.MaxValue;
    }

    void ClearChoices()
    {
        foreach (Transform child in choicesParent)
            Destroy(child.gameObject);
    }

    void DisableChoiceButtons()
    {
        foreach (Button btn in choicesParent.GetComponentsInChildren<Button>())
            btn.interactable = false;
    }

    public void ResolveChoice(EventChoiceData choice)
    {
        if (choiceResolved || GameManager.Instance == null || choice == null)
            return;

        choiceResolved = true;
        DisableChoiceButtons();

        if (resolveRoutine != null)
            StopCoroutine(resolveRoutine);

        resolveRoutine = StartCoroutine(ResolveChoiceRoutine(choice));
    }

    IEnumerator ResolveChoiceRoutine(EventChoiceData choice)
    {
        float winChance = CalculateChoiceWinChance(choice);
        int chancePercent = Mathf.RoundToInt(winChance * 100f);
        bool isRisky = winChance < 1f;
        bool isEn = IsEnglish();

        if (isRisky)
        {
            ApplyHologramEffect(resultText, suspenseTextColor);
            if (resultText != null)
            {
                resultText.text = isEn
                    ? $"ANALYZING PROBABILITY ({chancePercent}%)..."
                    : $"ANALIZANDO PROBABILIDAD ({chancePercent}%)...";
            }

            if (eventFeedback != null)
                yield return StartCoroutine(eventFeedback.PlaySuspenseRoutine(riskySuspenseDuration));
            else
                yield return new WaitForSecondsRealtime(Mathf.Max(0.2f, riskySuspenseDuration));
        }

        GameManager gm = GameManager.Instance;
        if (gm == null)
            yield break;

        int player = gm.playerEmpireIndex;
        EmpireStats baseStats = gm.GetEmpireBaseStats(player);

        bool success = !isRisky || UnityEngine.Random.value <= winChance;

        Color outcomeColor = success ? successTextColor : failTextColor;
        SetAllEventTextsColor(outcomeColor);

        string probWord = isEn ? "PROBABILITY" : "PROBABILIDAD";

        if (success)
        {
            gm.AddCredits(player, choice.rewardCredits);

            baseStats.power += choice.rewardPower;
            baseStats.defense += choice.rewardDefense;
            baseStats.accuracy += choice.rewardAccuracy;
            baseStats.morale += choice.rewardMorale;
            baseStats.intelligence += choice.rewardIntelligence;

            string formattedSuccess = FormatEventText(TranslateIfKey(choice.GetSuccessMessage()));
            if (chancePercent < 100)
                resultText.text = $"{formattedSuccess}\n<size=80%>[ {probWord}: {chancePercent}% ]</size>";
            else
                resultText.text = formattedSuccess;

            if (eventFeedback != null)
                eventFeedback.PlaySuccessFeedback();

            if (choice.nextEventOnSuccess != null && StoryEventManager.Instance != null)
                StoryEventManager.Instance.ScheduleFollowUpEvent(choice.nextEventOnSuccess, choice.followUpDelay, currentTargetPlanet);
        }
        else
        {
            List<string> consequences = new List<string>();

            int currentCredits = gm.GetCredits(player);
            int percentCreditsLoss = Mathf.RoundToInt(currentCredits * Mathf.Clamp01(choice.penaltyCreditsPercent));
            int totalCreditsLoss = choice.penaltyCredits + percentCreditsLoss;

            if (totalCreditsLoss > 0)
            {
                gm.RemoveCredits(player, totalCreditsLoss);
                consequences.Add($"-{totalCreditsLoss} CR");
            }

            baseStats.power -= choice.penaltyPower;
            baseStats.defense -= choice.penaltyDefense;
            baseStats.accuracy -= choice.penaltyAccuracy;
            baseStats.morale -= choice.penaltyMorale;
            baseStats.intelligence -= choice.penaltyIntelligence;

            if (choice.loseRandomPlanetOnFail)
            {
                PlanetData rebelled = gm.RebelSpecificEmpirePlanet(player, currentTargetPlanet);
                if (rebelled != null)
                    consequences.Add($"-{rebelled.GetDisplayName()}");
            }

            if (choice.destroyShipsPercentOnFail > 0f)
            {
                int lostShips = gm.DestroyEmpireShipsPercent(player, choice.destroyShipsPercentOnFail);
                if (lostShips > 0)
                    consequences.Add(isEn ? $"-{lostShips} Ships" : $"-{lostShips} Naves");
            }

            if (choice.resetSovereigntyOnFail)
            {
                int resetPlanets = gm.ResetEmpireSovereignty(player);
                if (resetPlanets > 0)
                    consequences.Add(isEn ? "-Sovereignty" : "-Soberania");
            }

            string formattedFail = FormatEventText(TranslateIfKey(choice.GetFailureMessage()));
            string probTag = $"{probWord}: {chancePercent}%";

            if (consequences.Count > 0)
                resultText.text = $"{formattedFail}\n<size=80%>[ {probTag} ] {string.Join(", ", consequences)}</size>";
            else
                resultText.text = $"{formattedFail}\n<size=80%>[ {probTag} ]</size>";

            if (eventFeedback != null)
                eventFeedback.PlayFailFeedback();

            if (choice.nextEventOnFail != null && StoryEventManager.Instance != null)
                StoryEventManager.Instance.ScheduleFollowUpEvent(choice.nextEventOnFail, choice.followUpDelay, currentTargetPlanet);
        }

        SetAllEventTextsColor(outcomeColor);

        baseStats.ClampMinimums();
        OnEventResolved?.Invoke(success);

        yield return new WaitForSecondsRealtime(2.4f);
        resolveRoutine = null;
        CloseEvent();
    }

    void CloseEvent()
    {
        StopTargetPlanetPulse();

        if (resolveRoutine != null)
        {
            StopCoroutine(resolveRoutine);
            resolveRoutine = null;
        }

        if (openRoutine != null)
        {
            StopCoroutine(openRoutine);
            openRoutine = null;
        }

        if (eventFeedback != null)
            eventFeedback.StopAndReset();

        if (panelRect != null)
            panelRect.localScale = baseScale;

        eventPanel.SetActive(false);
        Time.timeScale = 1f;

        if (StoryEventManager.Instance != null)
            StoryEventManager.Instance.NotifyEventClosed();

        OnEventClosed?.Invoke();
    }

    public void HideEvent()
    {
        CloseEvent();
    }
}