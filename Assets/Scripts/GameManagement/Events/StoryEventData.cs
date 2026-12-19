using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "RTS/Story Event")]
public class StoryEventData : ScriptableObject
{
    [Header("Spanish")]
    public string eventTitle;

    [TextArea]
    public string description;

    [Header("English (Opcional)")]
    public string eventTitleEn;

    [TextArea]
    public string descriptionEn;

    public List<EventChoiceData> choices =
        new List<EventChoiceData>();

    public string GetTitle()
    {
        bool isEn = LocalizationManager.Instance != null && LocalizationManager.Instance.IsEnglish();
        if (isEn && !string.IsNullOrWhiteSpace(eventTitleEn))
            return eventTitleEn;

        return eventTitle;
    }

    public string GetDescription()
    {
        bool isEn = LocalizationManager.Instance != null && LocalizationManager.Instance.IsEnglish();
        if (isEn && !string.IsNullOrWhiteSpace(descriptionEn))
            return descriptionEn;

        return description;
    }
}