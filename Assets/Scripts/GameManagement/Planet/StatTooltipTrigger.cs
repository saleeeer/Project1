using UnityEngine;
using UnityEngine.EventSystems;

public enum EmpireStatType
{
    Power,
    Defense,
    Accuracy,
    Morale,
    Intelligence
}

public class StatTooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public EmpireStatType statType;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (SpecialPlanetTooltipUI.Instance != null)
            SpecialPlanetTooltipUI.Instance.SetHoveredStat(statType);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (SpecialPlanetTooltipUI.Instance != null)
            SpecialPlanetTooltipUI.Instance.ClearHoveredStat(statType);
    }

    void OnDisable()
    {
        if (SpecialPlanetTooltipUI.Instance != null)
            SpecialPlanetTooltipUI.Instance.ClearHoveredStat(statType);
    }
}