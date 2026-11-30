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

    [Header("Texts")]
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI descriptionText;
    public TextMeshProUGUI resultText;

    [Header("Choices")]
    public Transform choicesParent;
    public GameObject choiceButtonPrefab;

    [Header("Feedback")]
    public EventFeedbackUI eventFeedback;

    StoryEventData currentEvent;
    bool choiceResolved = false;

    public bool IsEventOpen => eventPanel != null && eventPanel.activeSelf;

    void Awake()
    {
        Instance = this;

        if (eventFeedback == null)
            eventFeedback = GetComponent<EventFeedbackUI>();

        if (eventPanel != null)
            eventPanel.SetActive(false);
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