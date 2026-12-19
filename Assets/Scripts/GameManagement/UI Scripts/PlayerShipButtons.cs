using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

[System.Serializable]
public class EmpireShipButtonSprites
{
    public string empireName; // Ej: "Imperio 1", "Domain", "DarkOnes"
    public Sprite fighterSprite;
    public Sprite bomberSprite;
    public Sprite commanderSprite;
}

public class PlayerShipButtons : MonoBehaviour
{
    [Header("Referencias a las imagenes de los botones")]
    public Image fighterButtonImage;
    public Image bomberButtonImage;
    public Image commanderButtonImage;

    [Header("Sprites por imperio (mismo orden que la lista 'empires' en GameManager)")]
    public List<EmpireShipButtonSprites> empireSprites = new List<EmpireShipButtonSprites>();

    void OnEnable()
    {
        UpdateButtonSprites();
    }

    void Start()
    {
        UpdateButtonSprites();
    }

    public void UpdateButtonSprites()
    {
        if (empireSprites == null || empireSprites.Count == 0)
            return;

        int empireIndex = GetSelectedEmpireIndex();

        if (empireIndex < 0 || empireIndex >= empireSprites.Count)
            empireIndex = 0;

        EmpireShipButtonSprites chosen = empireSprites[empireIndex];

        if (fighterButtonImage != null && chosen.fighterSprite != null)
            fighterButtonImage.sprite = chosen.fighterSprite;

        if (bomberButtonImage != null && chosen.bomberSprite != null)
            bomberButtonImage.sprite = chosen.bomberSprite;

        if (commanderButtonImage != null && chosen.commanderSprite != null)
            commanderButtonImage.sprite = chosen.commanderSprite;
    }

    int GetSelectedEmpireIndex()
    {
        if (GameManager.Instance != null)
            return GameManager.Instance.playerEmpireIndex;

        return PlayerPrefs.GetInt("SelectedEmpire", 0);
    }

    public void SetEmpireIndex(int index)
    {
        if (empireSprites == null || empireSprites.Count == 0)
            return;

        if (index < 0 || index >= empireSprites.Count)
            return;

        EmpireShipButtonSprites chosen = empireSprites[index];

        if (fighterButtonImage != null && chosen.fighterSprite != null)
            fighterButtonImage.sprite = chosen.fighterSprite;

        if (bomberButtonImage != null && chosen.bomberSprite != null)
            bomberButtonImage.sprite = chosen.bomberSprite;

        if (commanderButtonImage != null && chosen.commanderSprite != null)
            commanderButtonImage.sprite = chosen.commanderSprite;
    }

    public void SpawnFighter()
    {
        SpawnShip(ShipType.Fighter);
    }

    public void SpawnBomber()
    {
        SpawnShip(ShipType.Bomber);
    }

    public void SpawnCommander()
    {
        SpawnShip(ShipType.Commander);
    }

    void SpawnShip(ShipType type)
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.buttonClick);

        if (GameManager.Instance == null)
            return;

        PlanetData selectedPlanet = GameManager.Instance.selectedOriginPlanet;

        if (selectedPlanet == null)
        {
            Debug.Log("No hay planeta seleccionado");
            return;
        }

        GameManager.Instance.selectedShipType = type;

        Debug.Log("BOTON PRESIONADO");

        selectedPlanet.SpawnPlayerShip();
    }
}