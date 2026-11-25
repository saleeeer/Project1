using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GalaxyGenerator : MonoBehaviour
{
    [Header("Prefabs")]
    public GameObject planetPrefab;

    [Header("Map Settings")]
    public int gridSize = 5;
    public float cellSize = 8f;
    public float spawnChance = 0.7f;
    public float randomOffset = 2f;

    [Header("Planet Distance")]
    public float minPlanetDistance = 3f;

    [Header("Connections")]
    public float connectionDistance = 12f;

    [Header("Planet List (For AI)")]
    public List<PlanetData> allPlanets = new List<PlanetData>();

    List<Vector3> planetPositions = new List<Vector3>();
    List<PlanetType> availableSpecialTypes = new List<PlanetType>();

    public static GalaxyGenerator Instance;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        GenerateGalaxy();
        AssignStartingEmpires();
    }

    void GenerateGalaxy()
    {
        planetPositions.Clear();
        allPlanets.Clear();

        availableSpecialTypes = new List<PlanetType>
        {
            PlanetType.AstraPrime,
            PlanetType.Valkurion,
            PlanetType.Novaeon,
            PlanetType.HeliosIX,
            PlanetType.Orionis,
            PlanetType.Dominia
        };

        for (int x = 0; x < gridSize; x++)
        {
            for (int y = 0; y < gridSize; y++)
            {
                Vector3 basePosition = new Vector3(x * cellSize, y * cellSize, 0);

                if (Random.value > spawnChance)
                    continue;

                Vector3 offset = new Vector3(
                    Random.Range(-randomOffset, randomOffset),
                    Random.Range(-randomOffset, randomOffset),
                    0
                );

                Vector3 finalPosition = basePosition + offset;

                if (IsTooClose(finalPosition))
                    continue;

                SpawnPlanet(finalPosition);
            }
        }

        ConnectPlanets();
    }

    void SpawnPlanet(Vector3 position)
    {
        GameObject planet = Instantiate(planetPrefab, position, Quaternion.identity);

        PlanetData data = planet.GetComponent<PlanetData>();

        if (data == null)
            data = planet.AddComponent<PlanetData>();

        data.planetType = GetRandomPlanetType();
        data.SetOwner(-1);

        allPlanets.Add(data);
        planetPositions.Add(position);
    }

    // ================= ASIGNACIÓN DE IMPERIOS =================

    void AssignStartingEmpires()
    {
        if (allPlanets == null || allPlanets.Count == 0 || GameManager.Instance == null)
            return;

        int playerEmpire = PlayerPrefs.GetInt("SelectedEmpire", 0);
        int empireCount = GameManager.Instance.empires.Count;

        List<PlanetData> available = new List<PlanetData>(allPlanets);

        // Priorizar planetas neutrales para el inicio para no regalar buffs desde el segundo 0
        List<PlanetData> neutralCandidates = available.FindAll(p => p.planetType == PlanetType.NeutralPlanet);

        PlanetData playerPlanet = neutralCandidates.Count > 0
            ? GetRandomFromList(neutralCandidates)
            : GetRandomFromList(available);

        available.Remove(playerPlanet);
        neutralCandidates.Remove(playerPlanet);

        playerPlanet.SetOwner(playerEmpire);
        playerPlanet.units = 15;

        for (int i = 0; i < empireCount; i++)
        {
            if (i == playerEmpire) continue;
            if (available.Count == 0) break;

            PlanetData enemyPlanet = neutralCandidates.Count > 0
                ? GetRandomFromList(neutralCandidates)
                : GetRandomFromList(available);

            available.Remove(enemyPlanet);
            neutralCandidates.Remove(enemyPlanet);

            enemyPlanet.SetOwner(i);
            enemyPlanet.units = 12;
        }

        foreach (PlanetData p in available)
        {
            p.SetOwner(-1);
            p.units = Random.Range(0, 5);
        }
    }

    PlanetData GetRandomFromList(List<PlanetData> list)
    {
        return list[Random.Range(0, list.Count)];
    }

    PlanetType GetRandomPlanetType()
    {
        if (availableSpecialTypes.Count == 0)
            return PlanetType.NeutralPlanet;

        int roll = Random.Range(0, 100);

        if (roll < 55)
            return PlanetType.NeutralPlanet;

        int idx = Random.Range(0, availableSpecialTypes.Count);
        PlanetType chosen = availableSpecialTypes[idx];
        availableSpecialTypes.RemoveAt(idx);
        return chosen;
    }

    // ================= CONEXIONES GARANTIZADAS =================

    bool IsTooClose(Vector3 position)
    {
        foreach (Vector3 other in planetPositions)
        {
            if (Vector3.Distance(position, other) < minPlanetDistance)
                return true;
        }

        return false;
    }

    void ConnectPlanets()
    {
        if (allPlanets.Count < 2)
            return;

        // 1. Árbol de expansión mínima (Prim) para asegurar que no queden islas desconectadas
        HashSet<PlanetData> connected = new HashSet<PlanetData>();
        connected.Add(allPlanets[0]);

        while (connected.Count < allPlanets.Count)
        {
            PlanetData bestA = null;
            PlanetData bestB = null;
            float bestDist = Mathf.Infinity;

            foreach (PlanetData a in connected)
            {
                foreach (PlanetData b in allPlanets)
                {
                    if (connected.Contains(b)) continue;

                    float d = Vector2.Distance(a.transform.position, b.transform.position);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        bestA = a;
                        bestB = b;
                    }
                }
            }

            if (bestA != null && bestB != null)
            {
                AddBidirectionalNeighbor(bestA, bestB);
                connected.Add(bestB);
            }
            else
            {
                break;
            }
        }

        // 2. Conexiones adicionales cercanas hasta un máximo de 3 vecinos
        int maxConnections = 3;

        foreach (PlanetData a in allPlanets)
        {
            if (a.neighbors.Count >= maxConnections)
                continue;

            List<PlanetData> sorted = new List<PlanetData>(allPlanets);
            sorted.Sort((b, c) =>
            {
                float distB = Vector2.Distance(a.transform.position, b.transform.position);
                float distC = Vector2.Distance(a.transform.position, c.transform.position);
                return distB.CompareTo(distC);
            });

            foreach (PlanetData b in sorted)
            {
                if (a == b) continue;
                if (a.neighbors.Count >= maxConnections) break;
                if (b.neighbors.Count >= maxConnections) continue;

                if (!a.neighbors.Contains(b))
                {
                    AddBidirectionalNeighbor(a, b);
                }
            }
        }
    }

    void AddBidirectionalNeighbor(PlanetData a, PlanetData b)
    {
        if (!a.neighbors.Contains(b))
            a.neighbors.Add(b);

        if (!b.neighbors.Contains(a))
            b.neighbors.Add(a);
    }

    // ================= GIZMOS =================

    void OnDrawGizmos()
    {
        DrawGrid();
        DrawConnections();
        DrawPlanets();
    }

    void DrawGrid()
    {
        Gizmos.color = Color.gray;

        for (int x = 0; x < gridSize; x++)
        {
            for (int y = 0; y < gridSize; y++)
            {
                Vector3 pos = new Vector3(x * cellSize, y * cellSize, 0);
                Gizmos.DrawWireCube(pos, Vector3.one * cellSize);
            }
        }
    }

    void DrawConnections()
    {
        if (allPlanets == null) return;

        Gizmos.color = Color.yellow;

        foreach (PlanetData planet in allPlanets)
        {
            if (planet == null) continue;

            foreach (PlanetData neighbor in planet.neighbors)
            {
                if (neighbor == null) continue;

                Gizmos.DrawLine(
                    planet.transform.position,
                    neighbor.transform.position
                );
            }
        }
    }

    void DrawPlanets()
    {
        if (allPlanets == null) return;

        Gizmos.color = Color.cyan;

        foreach (PlanetData planet in allPlanets)
        {
            if (planet != null)
            {
                Gizmos.DrawSphere(planet.transform.position, 0.3f);
            }
        }
    }
}