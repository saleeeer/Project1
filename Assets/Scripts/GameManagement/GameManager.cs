using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class DifficultySettings
{
    public GameDifficulty difficulty;

    [Tooltip("Multiplica el tiempo entre generación de unidades de la IA (menor = spawnea más rápido).")]
    public float aiSpawnIntervalMultiplier = 1f;

    [Tooltip("Multiplica el intervalo entre envíos de flota de la IA (menor = ataca más seguido).")]
    public float aiSendIntervalMultiplier = 1f;

    [Tooltip("Multiplica el tamaño máximo de flota que envía la IA por oleada.")]
    public float aiFleetSizeMultiplier = 1f;
}

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Empires")]
    public List<EmpireData> empires = new List<EmpireData>();

    [Header("Player")]
    public int playerEmpireIndex;

    [Header("Difficulty")]
    public GameDifficulty currentDifficulty = GameDifficulty.Normal;
    public List<DifficultySettings> difficultyConfigs = new List<DifficultySettings>()
    {
        new DifficultySettings
        {
            difficulty = GameDifficulty.Easy,
            aiSpawnIntervalMultiplier = 1.5f,
            aiSendIntervalMultiplier = 1.6f,
            aiFleetSizeMultiplier = 0.7f
        },
        new DifficultySettings
        {
            difficulty = GameDifficulty.Normal,
            aiSpawnIntervalMultiplier = 1.0f,
            aiSendIntervalMultiplier = 1.0f,
            aiFleetSizeMultiplier = 1.0f
        },
        new DifficultySettings
        {
            difficulty = GameDifficulty.Hard,
            aiSpawnIntervalMultiplier = 0.6f,
            aiSendIntervalMultiplier = 0.55f,
            aiFleetSizeMultiplier = 1.3f
        }
    };

    [Header("Selection")]
    public PlanetData selectedPlanet;

    [Header("Fleet")]
    public int maxFleetSize = 10;

    [Header("Fleet Limit")]
    public int maxShipsPerEmpire = 50;

    Dictionary<int, int> empireShipCount = new Dictionary<int, int>();
    Dictionary<int, int> empireCredits = new Dictionary<int, int>();

    [Header("Economy")]
    public float incomeInterval = 2f;

    [Header("Ships")]
    public ShipType selectedShipType = ShipType.Fighter;

    [Header("Empire 0 Ship Prefabs")]
    public GameObject empire0FighterPrefab;
    public GameObject empire0BomberPrefab;
    public GameObject empire0CommanderPrefab;

    [Header("Empire 1 Ship Prefabs")]
    public GameObject empire1FighterPrefab;
    public GameObject empire1BomberPrefab;
    public GameObject empire1CommanderPrefab;

    [Header("Costs")]
    public List<ShipCostData> shipCosts = new List<ShipCostData>();

    [Header("RTS Selection")]
    public PlanetData selectedOriginPlanet;

    public List<ShipMovement> allShips = new List<ShipMovement>();

    PlanetData[] cachedScenePlanets;

    void Awake()
    {
        Instance = this;

        playerEmpireIndex = PlayerPrefs.GetInt("SelectedEmpire", 0);
        currentDifficulty = (GameDifficulty)PlayerPrefs.GetInt("SelectedDifficulty", (int)GameDifficulty.Normal);

        InitEmpires();

        InvokeRepeating(
            nameof(GenerateIncome),
            incomeInterval,
            incomeInterval
        );
    }

    public DifficultySettings GetActiveDifficulty()
    {
        foreach (var cfg in difficultyConfigs)
        {
            if (cfg != null && cfg.difficulty == currentDifficulty)
                return cfg;
        }

        return new DifficultySettings { difficulty = currentDifficulty };
    }

    public float GetAISpawnIntervalMultiplier()
    {
        return Mathf.Max(0.1f, GetActiveDifficulty().aiSpawnIntervalMultiplier);
    }

    public float GetAISendIntervalMultiplier()
    {
        return Mathf.Max(0.1f, GetActiveDifficulty().aiSendIntervalMultiplier);
    }

    public int GetAIMaxFleetSize()
    {
        float mult = Mathf.Max(0.1f, GetActiveDifficulty().aiFleetSizeMultiplier);
        return Mathf.Max(1, Mathf.RoundToInt(maxFleetSize * mult));
    }

    void InitEmpires()
    {
        for (int i = 0; i < empires.Count; i++)
        {
            empireShipCount[i] = 0;
            empireCredits[i] = 50;
        }
    }

    IEnumerable<PlanetData> GetAllPlanets()
    {
        if (GalaxyGenerator.Instance != null &&
            GalaxyGenerator.Instance.allPlanets != null &&
            GalaxyGenerator.Instance.allPlanets.Count > 0)
        {
            return GalaxyGenerator.Instance.allPlanets;
        }

        if (cachedScenePlanets == null || cachedScenePlanets.Length == 0)
            cachedScenePlanets = FindObjectsOfType<PlanetData>();

        return cachedScenePlanets;
    }

    // ================= ECONOMÍA =================

    void GenerateIncome()
    {
        Dictionary<int, int> rawIncomeByEmpire = new Dictionary<int, int>();

        foreach (PlanetData p in GetAllPlanets())
        {
            if (p == null || p.ownerEmpireIndex == -1)
                continue;

            if (!rawIncomeByEmpire.ContainsKey(p.ownerEmpireIndex))
                rawIncomeByEmpire[p.ownerEmpireIndex] = 0;

            rawIncomeByEmpire[p.ownerEmpireIndex] += p.GetIncome();
        }

        foreach (var kvp in rawIncomeByEmpire)
        {
            int empire = kvp.Key;
            if (!empireCredits.ContainsKey(empire))
                continue;

            EmpireStats stats = GetEmpireTotalStats(empire);
            int finalIncome = Mathf.Max(1, Mathf.RoundToInt(kvp.Value * stats.GetIncomeMultiplier()));
            empireCredits[empire] += finalIncome;
        }
    }

    public int GetCredits(int empireIndex)
    {
        if (!empireCredits.ContainsKey(empireIndex))
            return 0;

        return empireCredits[empireIndex];
    }

    public bool SpendCredits(int empireIndex, int amount)
    {
        if (!empireCredits.ContainsKey(empireIndex))
            return false;

        if (empireCredits[empireIndex] < amount)
            return false;

        empireCredits[empireIndex] -= amount;
        return true;
    }

    public int GetPlanetIncome(PlanetData planet)
    {
        return planet.baseIncome;
    }

    // ================= COSTOS =================

    public int GetShipCost(ShipType type)
    {
        foreach (var data in shipCosts)
        {
            if (data.shipType == type)
                return data.cost;
        }

        return 0;
    }

    public void AddCredits(int empire, int amount)
    {
        if (!empireCredits.ContainsKey(empire))
            return;

        empireCredits[empire] += amount;
    }

    public void RemoveCredits(int empire, int amount)
    {
        if (!empireCredits.ContainsKey(empire))
            return;

        empireCredits[empire] = Mathf.Max(0, empireCredits[empire] - amount);
    }

    // ================= SPAWN CONTROL =================

    public bool CanSpawnShip(int empireIndex)
    {
        if (!empireShipCount.ContainsKey(empireIndex))
            return false;

        return empireShipCount[empireIndex] < maxShipsPerEmpire;
    }

    // ================= PREFABS =================

    public GameObject GetShipPrefab(ShipType type, int empireIndex)
    {
        switch (empireIndex)
        {
            case 0:
                switch (type)
                {
                    case ShipType.Fighter: return empire0FighterPrefab;
                    case ShipType.Bomber: return empire0BomberPrefab;
                    case ShipType.Commander: return empire0CommanderPrefab;
                }
                break;

            case 1:
                switch (type)
                {
                    case ShipType.Fighter: return empire1FighterPrefab;
                    case ShipType.Bomber: return empire1BomberPrefab;
                    case ShipType.Commander: return empire1CommanderPrefab;
                }
                break;
        }

        Debug.LogError("No existe un prefab para Empire " + empireIndex + " y ShipType " + type);
        return null;
    }

    public ShipType GetAIShipType(int empireIndex)
    {
        int r = Random.Range(0, 3);
        if (r == 0) return ShipType.Fighter;
        if (r == 1) return ShipType.Bomber;
        return ShipType.Commander;
    }

    // ================= COLOR =================

    public Color GetEmpireColor(int index)
    {
        if (index < 0 || index >= empires.Count)
            return Color.white;

        return empires[index].color;
    }

    // ================= STATS =================

    public EmpireStats GetEmpireTotalStats(int index)
    {
        if (index < 0 || index >= empires.Count)
            return new EmpireStats();

        EmpireStats total = empires[index].stats.Clone();
        total.ClampMinimums();

        foreach (PlanetData planet in GetAllPlanets())
        {
            if (planet == null || planet.ownerEmpireIndex != index)
                continue;

            planet.ApplyDynamicModifiers(total);
        }

        total.ClampMinimums();
        return total;
    }

    public bool IsEmpireAlive(int empireIndex)
    {
        foreach (PlanetData planet in GetAllPlanets())
        {
            if (planet != null && planet.ownerEmpireIndex == empireIndex)
                return true;
        }

        foreach (ShipMovement ship in allShips)
        {
            if (ship != null && ship.empireIndex == empireIndex)
                return true;
        }

        return false;
    }

    public EmpireStats GetEmpireBaseStats(int index)
    {
        if (index < 0 || index >= empires.Count)
            return null;

        return empires[index].stats;
    }

    // ================= SHIPS =================

    public void RegisterShip(ShipMovement ship)
    {
        if (ship == null || allShips.Contains(ship))
            return;

        allShips.Add(ship);

        if (!empireShipCount.ContainsKey(ship.empireIndex))
            empireShipCount[ship.empireIndex] = 0;

        empireShipCount[ship.empireIndex]++;
    }

    public void UnregisterShip(ShipMovement ship)
    {
        if (ship == null || !allShips.Remove(ship))
            return;

        if (!empireShipCount.ContainsKey(ship.empireIndex))
            return;

        empireShipCount[ship.empireIndex] = Mathf.Max(0, empireShipCount[ship.empireIndex] - 1);
    }
}