using UnityEngine;
using TMPro;

public class PlanetShipCountFeedback : MonoBehaviour
{
    [Header("UI Reference")]
    public TextMeshPro shipCountText;

    [Header("Position & Style")]
    public Vector3 textOffset = new Vector3(0f, 1.4f, 0f);
    public float fontSize = 4f;
    public Color textColor = Color.white;

    [Header("Sorting")]
    public string sortingLayerName = "Default";
    public int sortingOrder = 20;

    PlanetData planet;
    int lastDisplayedCount = -1;

    void Awake()
    {
        planet = GetComponent<PlanetData>();

        if (shipCountText == null)
            CreateWorldText();

        SetVisible(false);
    }

    void Update()
    {
        if (GameManager.Instance == null || planet == null || shipCountText == null)
            return;

        int playerEmpire = GameManager.Instance.playerEmpireIndex;

        bool shouldShow =
            planet.CanBeTargeted &&
            planet.ownerEmpireIndex == playerEmpire &&
            GameManager.Instance.selectedOriginPlanet == planet;

        if (!shouldShow)
        {
            SetVisible(false);
            lastDisplayedCount = -1;
            return;
        }

        SetVisible(true);

        int count = CountStationedPlayerShips(playerEmpire);
        if (count != lastDisplayedCount)
        {
            lastDisplayedCount = count;
            shipCountText.text = count.ToString();
        }
    }

    int CountStationedPlayerShips(int playerEmpire)
    {
        int count = 0;

        foreach (ShipMovement ship in GameManager.Instance.allShips)
        {
            if (ship == null)
                continue;

            if (ship.empireIndex != playerEmpire || !ship.isPlayerControlled)
                continue;

            if (ship.currentPlanet != planet)
                continue;

            if (!ship.CanReceiveFleetOrder)
                continue;

            count++;
        }

        return count;
    }

    void CreateWorldText()
    {
        GameObject textObj = new GameObject("ShipCountText");
        textObj.transform.SetParent(transform, false);
        textObj.transform.localPosition = textOffset;

        shipCountText = textObj.AddComponent<TextMeshPro>();
        shipCountText.alignment = TextAlignmentOptions.Center;
        shipCountText.fontSize = fontSize;
        shipCountText.color = textColor;
        shipCountText.text = "";

        MeshRenderer mr = shipCountText.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            mr.sortingLayerName = sortingLayerName;
            mr.sortingOrder = sortingOrder;
        }
    }

    void SetVisible(bool visible)
    {
        if (shipCountText != null && shipCountText.gameObject.activeSelf != visible)
            shipCountText.gameObject.SetActive(visible);
    }
}