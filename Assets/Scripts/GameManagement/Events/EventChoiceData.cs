using UnityEngine;

[System.Serializable]
public class EventChoiceData
{
    [Header("Textos en Espanol")]
    public string choiceText;
    public string customRequirementHint;
    [TextArea] public string successMessage;
    [TextArea] public string failureMessage;

    [Header("Textos en Ingles (Opcional)")]
    public string choiceTextEn;
    public string customRequirementHintEn;
    [TextArea] public string successMessageEn;
    [TextArea] public string failureMessageEn;

    [Header("Requirements")]
    public float requiredPower = 0f;
    public float requiredDefense = 0f;
    public float requiredAccuracy = 0f;
    public float requiredIntelligence = 0f;
    public float requiredMorale = 0f;

    [Header("Scaling")]
    public bool scaleWithEmpireSize = false;
    public float requirementGrowthPerPlanet = 0.05f;

    [Header("Rewards (Success)")]
    public int rewardCredits = 0;
    public float rewardPower = 0f;
    public float rewardDefense = 0f;
    public float rewardAccuracy = 0f;
    public float rewardIntelligence = 0f;
    public float rewardMorale = 0f;

    [Header("Penalties (Fail)")]
    public int penaltyCredits = 0;
    [Range(0f, 1f)] public float penaltyCreditsPercent = 0f;
    public float penaltyPower = 0f;
    public float penaltyDefense = 0f;
    public float penaltyAccuracy = 0f;
    public float penaltyIntelligence = 0f;
    public float penaltyMorale = 0f;
    public bool loseRandomPlanetOnFail = false;
    [Range(0f, 1f)] public float destroyShipsPercentOnFail = 0f;
    public bool resetSovereigntyOnFail = false;

    [Header("Follow-up Event")]
    public StoryEventData nextEventOnSuccess;
    public StoryEventData nextEventOnFail;
    public float followUpDelay = 15f;

    public string GetChoiceText()
    {
        bool isEn = LocalizationManager.Instance != null && LocalizationManager.Instance.IsEnglish();
        if (isEn && !string.IsNullOrWhiteSpace(choiceTextEn))
            return choiceTextEn;

        return choiceText;
    }

    public string GetCustomRequirementHint()
    {
        bool isEn = LocalizationManager.Instance != null && LocalizationManager.Instance.IsEnglish();
        if (isEn && !string.IsNullOrWhiteSpace(customRequirementHintEn))
            return customRequirementHintEn;

        return customRequirementHint;
    }

    public string GetSuccessMessage()
    {
        bool isEn = LocalizationManager.Instance != null && LocalizationManager.Instance.IsEnglish();
        if (isEn && !string.IsNullOrWhiteSpace(successMessageEn))
            return successMessageEn;

        return successMessage;
    }

    public string GetFailureMessage()
    {
        bool isEn = LocalizationManager.Instance != null && LocalizationManager.Instance.IsEnglish();
        if (isEn && !string.IsNullOrWhiteSpace(failureMessageEn))
            return failureMessageEn;

        return failureMessage;
    }
}