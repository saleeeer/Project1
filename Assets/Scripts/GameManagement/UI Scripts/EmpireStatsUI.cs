using UnityEngine;
using TMPro;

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
    [Tooltip("Segundos que permanece visible la flecha tras un cambio en la estadística.")]
    public float arrowDisplayDuration = 2.5f;

    float timer;
    bool initialized;

    float prevPower;
    float prevDefense;
    float prevAccuracy;
    float prevMorale;
    float prevIntelligence;

    float powerArrowTimer;
    float defenseArrowTimer;
    float accuracyArrowTimer;
    float moraleArrowTimer;
    float intelligenceArrowTimer;

    void Start()
    {
        HideAllArrows();
    }

    void Update()
    {
        if (GameManager.Instance == null)
            return;

        UpdateArrowTimers();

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

        if (!initialized)
        {
            prevPower = stats.power;
            prevDefense = stats.defense;
            prevAccuracy = stats.accuracy;
            prevMorale = stats.morale;
            prevIntelligence = stats.intelligence;
            initialized = true;
            return;
        }

        CheckStatChange(stats.power, ref prevPower, powerUpArrow, powerDownArrow, ref powerArrowTimer);
        CheckStatChange(stats.defense, ref prevDefense, defenseUpArrow, defenseDownArrow, ref defenseArrowTimer);
        CheckStatChange(stats.accuracy, ref prevAccuracy, accuracyUpArrow, accuracyDownArrow, ref accuracyArrowTimer);
        CheckStatChange(stats.morale, ref prevMorale, moraleUpArrow, moraleDownArrow, ref moraleArrowTimer);
        CheckStatChange(stats.intelligence, ref prevIntelligence, intelligenceUpArrow, intelligenceDownArrow, ref intelligenceArrowTimer);
    }

    void CheckStatChange(
        float currentValue,
        ref float previousValue,
        GameObject upArrow,
        GameObject downArrow,
        ref float hideTimer)
    {
        float diff = currentValue - previousValue;
        previousValue = currentValue;

        if (Mathf.Abs(diff) < 0.01f)
            return;

        bool increased = diff > 0f;

        if (upArrow != null) upArrow.SetActive(increased);
        if (downArrow != null) downArrow.SetActive(!increased);

        hideTimer = arrowDisplayDuration;
    }

    void UpdateArrowTimers()
    {
        TickArrowTimer(ref powerArrowTimer, powerUpArrow, powerDownArrow);
        TickArrowTimer(ref defenseArrowTimer, defenseUpArrow, defenseDownArrow);
        TickArrowTimer(ref accuracyArrowTimer, accuracyUpArrow, accuracyDownArrow);
        TickArrowTimer(ref moraleArrowTimer, moraleUpArrow, moraleDownArrow);
        TickArrowTimer(ref intelligenceArrowTimer, intelligenceUpArrow, intelligenceDownArrow);
    }

    void TickArrowTimer(ref float hideTimer, GameObject upArrow, GameObject downArrow)
    {
        if (hideTimer <= 0f)
            return;

        hideTimer -= Time.deltaTime;
        if (hideTimer <= 0f)
        {
            if (upArrow != null) upArrow.SetActive(false);
            if (downArrow != null) downArrow.SetActive(false);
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