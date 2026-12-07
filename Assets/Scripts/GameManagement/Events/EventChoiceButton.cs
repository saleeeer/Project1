using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class EventChoiceButton : MonoBehaviour
{
    public TextMeshProUGUI buttonText;

    EventChoiceData currentChoice;

    const string COLOR_PASS = "#4ADE80"; 
    const string COLOR_CLOSE = "#FACC15"; 
    const string COLOR_FAIL = "#F87171";  

    public void Setup(EventChoiceData choice)
    {
        currentChoice = choice;

        float mult = EventUIManager.Instance != null
            ? EventUIManager.Instance.GetChoiceRequirementMultiplier(choice)
            : 1f;

        EmpireStats playerStats = GameManager.Instance != null
            ? GameManager.Instance.GetEmpireTotalStats(GameManager.Instance.playerEmpireIndex)
            : new EmpireStats();

        string label = EventUIManager.Instance != null
            ? EventUIManager.Instance.FormatEventText(choice.choiceText)
            : choice.choiceText;

        string reqSummary = BuildRequirementsText(choice, mult, playerStats);

        if (string.IsNullOrEmpty(reqSummary))
            buttonText.text = label;
        else
            buttonText.text = $"{label}\n<size=72%>{reqSummary}</size>";
    }

    string BuildRequirementsText(EventChoiceData choice, float mult, EmpireStats stats)
    {
        List<string> reqs = new List<string>();

        if (choice.requiredPower > 0f)
            reqs.Add(FormatColoredStat("POD", choice.requiredPower * mult, stats.power));

        if (choice.requiredDefense > 0f)
            reqs.Add(FormatColoredStat("DEF", choice.requiredDefense * mult, stats.defense));

        if (choice.requiredAccuracy > 0f)
            reqs.Add(FormatColoredStat("PRE", choice.requiredAccuracy * mult, stats.accuracy));

        if (choice.requiredIntelligence > 0f)
            reqs.Add(FormatColoredStat("INT", choice.requiredIntelligence * mult, stats.intelligence));

        if (choice.requiredMorale > 0f)
            reqs.Add(FormatColoredStat("MOR", choice.requiredMorale * mult, stats.morale));

        if (reqs.Count == 0)
            return "";

        return string.Join(" - ", reqs);
    }

    string FormatColoredStat(string label, float required, float current)
    {
        string hex;
        if (current >= required)
            hex = COLOR_PASS;
        else if (required - current <= 0.8f)
            hex = COLOR_CLOSE;
        else
            hex = COLOR_FAIL;

        return $"<color={hex}>{label} {required:0.0}</color>";
    }

    public void Click()
    {
        if (EventUIManager.Instance == null)
            return;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.buttonClick);

        EventUIManager.Instance.ResolveChoice(currentChoice);
    }
}