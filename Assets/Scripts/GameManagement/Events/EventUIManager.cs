using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System;
using System.Collections;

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

    [Header("Texts")]
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI descriptionText;
    public TextMeshProUGUI resultText;

    [Header("Choices")]
    public Transform choicesParent;
    public GameObject choiceButtonPrefab;

    EventFeedbackUI eventFeedback;
    StoryEventData currentEvent;
    bool choiceResolved = false;

    RectTransform panelRect;
    CanvasGroup canvasGroup;
    Vector3 baseScale = Vector3.one;
    Coroutine openRoutine;

    public bool IsEventOpen => eventPanel != null && eventPanel.activeSelf;

    void Awake()
    {
        Instance = this;
        eventFeedback = GetComponent<EventFeedbackUI>();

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

    public void ShowEvent(StoryEventData data)
    {
        currentEvent = data;
        choiceResolved = false;

        eventPanel.SetActive(true);

        titleText.text = data.eventTitle;
        descriptionText.text = data.description;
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

        Time.timeScale = 0f;

        if (openRoutine != null)
            StopCoroutine(openRoutine);

        openRoutine = StartCoroutine(PlayHorizontalVirtualScreenOpen());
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

            // Fase 1 (0 -> 0.35): linea vertical fina en el centro
            // Fase 2 (0.35 -> 1.0): despliegue horizontal del medio hacia afuera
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

        int player = GameManager.Instance.playerEmpireIndex;

        EmpireStats baseStats = GameManager.Instance.GetEmpireBaseStats(player);
        EmpireStats totalStats = GameManager.Instance.GetEmpireTotalStats(player);

        bool success =
            totalStats.power >= choice.requiredPower &&
            totalStats.defense >= choice.requiredDefense &&
            totalStats.accuracy >= choice.requiredAccuracy &&
            totalStats.intelligence >= choice.requiredIntelligence &&
            totalStats.morale >= choice.requiredMorale;

        if (success)
        {
            GameManager.Instance.AddCredits(player, choice.rewardCredits);

            baseStats.power += choice.rewardPower;
            baseStats.defense += choice.rewardDefense;
            baseStats.accuracy += choice.rewardAccuracy;
            baseStats.morale += choice.rewardMorale;
            baseStats.intelligence += choice.rewardIntelligence;

            resultText.text = choice.successMessage;

            if (eventFeedback != null)
                eventFeedback.PlaySuccessFeedback();
        }
        else
        {
            GameManager.Instance.RemoveCredits(player, choice.penaltyCredits);

            baseStats.power -= choice.penaltyPower;
            baseStats.defense -= choice.penaltyDefense;
            baseStats.accuracy -= choice.penaltyAccuracy;
            baseStats.morale -= choice.penaltyMorale;
            baseStats.intelligence -= choice.penaltyIntelligence;

            resultText.text = choice.failureMessage;

            if (eventFeedback != null)
                eventFeedback.PlayFailFeedback();
        }

        baseStats.ClampMinimums();
        OnEventResolved?.Invoke(success);

        StartCoroutine(CloseAfterDelay());
    }

    IEnumerator CloseAfterDelay()
    {
        yield return new WaitForSecondsRealtime(2f);
        CloseEvent();
    }

    void CloseEvent()
    {
        if (openRoutine != null)
        {
            StopCoroutine(openRoutine);
            openRoutine = null;
        }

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