using UnityEngine;

[System.Serializable]
public class EmpireData
{
    public string empireName;
    public Color color = Color.white;
    public EmpireStats stats = new EmpireStats();

    [Header("Ship Prefabs")]
    public GameObject fighterPrefab;
    public GameObject bomberPrefab;
    public GameObject commanderPrefab;

    public GameObject GetShipPrefab(ShipType type)
    {
        switch (type)
        {
            case ShipType.Fighter: return fighterPrefab;
            case ShipType.Bomber: return bomberPrefab;
            case ShipType.Commander: return commanderPrefab;
            default: return null;
        }
    }
}