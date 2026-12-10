using UnityEngine;

[System.Serializable]
public class EventChoiceData
{
    public string choiceText;

    [Header("Narrative Hint (Opcional - Si queda vacio se genera segun las stats)")]
    [TextArea(1, 2)]
    public string customRequirementHint;

    [Header("Required Stats (Base)")]
    public float requiredPower = 0f;
    public float requiredDefense = 0f;
    public float requiredAccuracy = 0f;
    public float requiredIntelligence = 0f;
    public float requiredMorale = 0f;

    [Header("Dynamic Scaling")]
    public bool scaleWithEmpireSize = true;
    [Range(0f, 1f)]
    public float requirementGrowthPerPlanet = 0.08f;

    [Header("Success Rewards")]
    public int rewardCredits = 0;

    public float rewardPower = 0f;
    public float rewardDefense = 0f;
    public float rewardAccuracy = 0f;
    public float rewardMorale = 0f;
    public float rewardIntelligence = 0f;

    [Header("Failure Stat & Credit Penalties")]
    public int penaltyCredits = 0;
    [Range(0f, 1f)]
    public float penaltyCreditsPercent = 0f;

    public float penaltyPower = 0f;
    public float penaltyDefense = 0f;
    public float penaltyAccuracy = 0f;
    public float penaltyMorale = 0f;
    public float penaltyIntelligence = 0f;

    [Header("Failure Map Consequences (Late Game Danger)")]
    public bool loseRandomPlanetOnFail = false;
    [Range(0f, 1f)]
    public float destroyShipsPercentOnFail = 0f;
    public bool resetSovereigntyOnFail = false;

    [Header("Chain / Follow-Up Events")]
    public StoryEventData nextEventOnSuccess;
    public StoryEventData nextEventOnFail;
    public float followUpDelay = 25f;

    [TextArea]
    public string successMessage;

    [TextArea]
    public string failureMessage;
}