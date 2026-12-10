using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class EventChoiceButton : MonoBehaviour
{
    public TextMeshProUGUI buttonText;

    [Header("Hint Style")]
    [Tooltip("Color fijo de terminal/HUD para que la pista tenga estilo propio sin revelar si ganas o perdes.")]
    public string hintHexColor = "#7DD3FC";
    public bool includeIntensityCue = true;

    EventChoiceData currentChoice;

    public void Setup(EventChoiceData choice)
    {
        currentChoice = choice;

        float mult = EventUIManager.Instance != null
            ? EventUIManager.Instance.GetChoiceRequirementMultiplier(choice)
            : 1f;

        string label = EventUIManager.Instance != null
            ? EventUIManager.Instance.FormatEventText(choice.choiceText)
            : choice.choiceText;

        string hintSummary = BuildHintText(choice, mult);

        if (string.IsNullOrEmpty(hintSummary))
            buttonText.text = label;
        else
            buttonText.text = $"{label}\n<size=72%><color={hintHexColor}>[ {hintSummary} ]</color></size>";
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
        float highestReq = 0f;

        if (choice.requiredPower > 0f)
        {
            float req = choice.requiredPower * mult;
            highestReq = Mathf.Max(highestReq, req);
            clues.Add(GetPowerClue(req));
        }

        if (choice.requiredDefense > 0f)
        {
            float req = choice.requiredDefense * mult;
            highestReq = Mathf.Max(highestReq, req);
            clues.Add(GetDefenseClue(req));
        }

        if (choice.requiredAccuracy > 0f)
        {
            float req = choice.requiredAccuracy * mult;
            highestReq = Mathf.Max(highestReq, req);
            clues.Add(GetAccuracyClue(req));
        }

        if (choice.requiredIntelligence > 0f)
        {
            float req = choice.requiredIntelligence * mult;
            highestReq = Mathf.Max(highestReq, req);
            clues.Add(GetIntelligenceClue(req));
        }

        if (choice.requiredMorale > 0f)
        {
            float req = choice.requiredMorale * mult;
            highestReq = Mathf.Max(highestReq, req);
            clues.Add(GetMoraleClue(req));
        }

        string joined = JoinCluesNaturally(clues);

        if (includeIntensityCue && highestReq >= 3.5f)
            return $"Pide {joined} (pesado)";

        return $"Pide {joined}";
    }

    string GetPowerClue(float req)
    {
        if (req >= 3.5f) return "pegar muy fuerte";
        if (req >= 2.0f) return "buena potencia";
        return "algo de ataque";
    }

    string GetDefenseClue(float req)
    {
        if (req >= 3.5f) return "aguantar de todo";
        if (req >= 2.0f) return "buen blindaje";
        return "algo de aguante";
    }

    string GetAccuracyClue(float req)
    {
        if (req >= 3.5f) return "no fallar ni un tiro";
        if (req >= 2.0f) return "buena punteria";
        return "algo de punteria";
    }

    string GetIntelligenceClue(float req)
    {
        if (req >= 3.5f) return "cerebro de sobra";
        if (req >= 2.0f) return "buena tactica";
        return "un poco de astucia";
    }

    string GetMoraleClue(float req)
    {
        if (req >= 3.5f) return "coraje a prueba de balas";
        if (req >= 2.0f) return "tropa firme";
        return "ganas en la flota";
    }

    string JoinCluesNaturally(List<string> clues)
    {
        if (clues.Count == 1)
            return clues[0];

        if (clues.Count == 2)
            return $"{clues[0]} y {clues[1]}";

        string allButLast = string.Join(", ", clues.GetRange(0, clues.Count - 1));
        return $"{allButLast} y {clues[clues.Count - 1]}";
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