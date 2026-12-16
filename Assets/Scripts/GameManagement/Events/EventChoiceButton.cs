using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class EventChoiceButton : MonoBehaviour
{
    public TextMeshProUGUI buttonText;

    [Header("Hint Style")]
    public string hintHexColor = "#FF9AA2";
    [Tooltip("Muestra en MAYUSCULAS cuando la exigencia es alta (>= 3.5).")]
    public bool uppercaseHighRequirement = true;

    [Header("Win Chance Colors")]
    public string highChanceHex = "#4ADE80";   // >= 75% (Verde)
    public string mediumChanceHex = "#FACC15"; // 40% - 74% (Amarillo)
    public string lowChanceHex = "#F87171";    // < 40% (Rojo)

    EventChoiceData currentChoice;

    public void Setup(EventChoiceData choice)
    {
        currentChoice = choice;

        if (EventUIManager.Instance != null)
            EventUIManager.Instance.ApplyHologramEffect(buttonText);

        float mult = EventUIManager.Instance != null
            ? EventUIManager.Instance.GetChoiceRequirementMultiplier(choice)
            : 1f;

        float winChance = EventUIManager.Instance != null
            ? EventUIManager.Instance.CalculateChoiceWinChance(choice)
            : 1f;

        int chancePercent = Mathf.RoundToInt(winChance * 100f);
        string chanceColor = GetChanceColorHex(chancePercent);
        string chanceTag = $"<color={chanceColor}>{chancePercent}%</color>";

        string label = EventUIManager.Instance != null
            ? EventUIManager.Instance.FormatEventText(choice.choiceText)
            : choice.choiceText;

        string hintSummary = BuildHintText(choice, mult);

        if (string.IsNullOrEmpty(hintSummary))
        {
            buttonText.text = $"{label}\n<size=72%><color={hintHexColor}>[ {chanceTag} ]</color></size>";
        }
        else
        {
            buttonText.text = $"{label}\n<size=72%><color={hintHexColor}>[ {hintSummary} · {chanceTag} ]</color></size>";
        }
    }

    string GetChanceColorHex(int percent)
    {
        if (percent >= 75) return highChanceHex;
        if (percent >= 40) return mediumChanceHex;
        return lowChanceHex;
    }

    string BuildHintText(EventChoiceData choice, float mult)
    {
        if (!HasAnyRequirement(choice))
            return "";

        if (!string.IsNullOrWhiteSpace(choice.customRequirementHint))
        {
            return EventUIManager.Instance != null
                ? EventUIManager.Instance.FormatEventText(choice.customRequirementHint.Trim())
                : choice.customRequirementHint.Trim();
        }

        return GenerateAutomaticHint(choice, mult);
    }

    bool HasAnyRequirement(EventChoiceData choice)
    {
        return choice.requiredPower > 0f ||
               choice.requiredDefense > 0f ||
               choice.requiredAccuracy > 0f ||
               choice.requiredIntelligence > 0f ||
               choice.requiredMorale > 0f;
    }

    string GenerateAutomaticHint(EventChoiceData choice, float mult)
    {
        List<string> clues = new List<string>();

        if (choice.requiredPower > 0f)
            clues.Add(FormatWord(GetPowerWord(choice.requiredPower * mult), choice.requiredPower * mult));

        if (choice.requiredDefense > 0f)
            clues.Add(FormatWord(GetDefenseWord(choice.requiredDefense * mult), choice.requiredDefense * mult));

        if (choice.requiredAccuracy > 0f)
            clues.Add(FormatWord(GetAccuracyWord(choice.requiredAccuracy * mult), choice.requiredAccuracy * mult));

        if (choice.requiredIntelligence > 0f)
            clues.Add(FormatWord(GetIntelligenceWord(choice.requiredIntelligence * mult), choice.requiredIntelligence * mult));

        if (choice.requiredMorale > 0f)
            clues.Add(FormatWord(GetMoraleWord(choice.requiredMorale * mult), choice.requiredMorale * mult));

        return string.Join(" · ", clues);
    }

    string FormatWord(string word, float req)
    {
        if (uppercaseHighRequirement && req >= 3.5f)
            return word.ToUpperInvariant();

        return word;
    }

    string GetPowerWord(float req)
    {
        if (req >= 3.5f) return "Devastacion";
        if (req >= 2.0f) return "Potencia";
        return "Fuerza";
    }

    string GetDefenseWord(float req)
    {
        if (req >= 3.5f) return "Fortaleza";
        if (req >= 2.0f) return "Blindaje";
        return "Resistencia";
    }

    string GetAccuracyWord(float req)
    {
        if (req >= 3.5f) return "Letalidad";
        if (req >= 2.0f) return "Precision";
        return "Punteria";
    }

    string GetIntelligenceWord(float req)
    {
        if (req >= 3.5f) return "Genio";
        if (req >= 2.0f) return "Tactica";
        return "Astucia";
    }

    string GetMoraleWord(float req)
    {
        if (req >= 3.5f) return "Fanatismo";
        if (req >= 2.0f) return "Coraje";
        return "Moral";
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