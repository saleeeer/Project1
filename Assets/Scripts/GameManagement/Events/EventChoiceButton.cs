using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class EventChoiceButton : MonoBehaviour
{
    public TextMeshProUGUI buttonText;

    EventChoiceData currentChoice;

    public void Setup(EventChoiceData choice)
    {
        currentChoice = choice;

        float mult = EventUIManager.Instance != null
            ? EventUIManager.Instance.GetChoiceRequirementMultiplier(choice)
            : 1f;

        string reqSummary = BuildRequirementsText(choice, mult);

        if (string.IsNullOrEmpty(reqSummary))
            buttonText.text = choice.choiceText;
        else
            buttonText.text = $"{choice.choiceText}\n<size=70%><color=#FFD166>{reqSummary}</color></size>";
    }

    string BuildRequirementsText(EventChoiceData choice, float mult)
    {
        List<string> reqs = new List<string>();

        if (choice.requiredPower > 0f)
            reqs.Add($"POD {(choice.requiredPower * mult):0.0}");

        if (choice.requiredDefense > 0f)
            reqs.Add($"DEF {(choice.requiredDefense * mult):0.0}");

        if (choice.requiredAccuracy > 0f)
            reqs.Add($"PRE {(choice.requiredAccuracy * mult):0.0}");

        if (choice.requiredIntelligence > 0f)
            reqs.Add($"INT {(choice.requiredIntelligence * mult):0.0}");

        if (choice.requiredMorale > 0f)
            reqs.Add($"MOR {(choice.requiredMorale * mult):0.0}");

        if (reqs.Count == 0)
            return "";

        return string.Join(" - ", reqs);
    }

    public void Click()
    {
        if (EventUIManager.Instance == null)
            return;

        AudioManager.Instance.PlaySFX(AudioManager.Instance.buttonClick);

        EventUIManager.Instance.ResolveChoice(
            currentChoice
        );
    }
}