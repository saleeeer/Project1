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
    public int maxConnectionsPerPlanet = 4;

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

        if (StarlaneNetwork.Instance != null)
            StarlaneNetwork.Instance.BuildNetwork();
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

    // ================= ASIGNACION DE IMPERIOS =================

    void AssignStartingEmpires()
    {
        if (allPlanets == null || allPlanets.Count == 0 || GameManager.Instance == null)
            return;

        int playerEmpire = PlayerPrefs.GetInt("SelectedEmpire", 0);
        int empireCount = Mathf.Min(GameManager.Instance.empires.Count, allPlanets.Count);

        if (empireCount <= 0)
            return;

        List<PlanetData> neutralCandidates = allPlanets.FindAll(p => p.planetType == PlanetType.NeutralPlanet);
        List<PlanetData> candidatePool = neutralCandidates.Count >= empireCount
            ? new List<PlanetData>(neutralCandidates)
            : new List<PlanetData>(allPlanets);

        List<PlanetData> chosenHomes = SelectFarthestPlanets(candidatePool, empireCount);

        PlanetData playerPlanet = chosenHomes[0];
        playerPlanet.SetOwner(playerEmpire);
        playerPlanet.units = 15;
        SpawnStartingFighter(playerPlanet, playerEmpire, true);

        int homeIdx = 1;
        for (int i = 0; i < empireCount; i++)
        {
            if (i == playerEmpire) continue;
            if (homeIdx >= chosenHomes.Count) break;

            PlanetData enemyPlanet = chosenHomes[homeIdx];
            homeIdx++;

            enemyPlanet.SetOwner(i);
            enemyPlanet.units = 12;
            SpawnStartingFighter(enemyPlanet, i, false);
        }

        HashSet<PlanetData> assignedSet = new HashSet<PlanetData>(chosenHomes);
        foreach (PlanetData p in allPlanets)
        {
            if (assignedSet.Contains(p))
                continue;

            p.SetOwner(-1);
            p.units = Random.Range(0, 5);
        }
    }

    List<PlanetData> SelectFarthestPlanets(List<PlanetData> pool, int count)
    {
        List<PlanetData> selected = new List<PlanetData>();

        if (pool == null || pool.Count == 0 || count <= 0)
            return selected;

        if (pool.Count == 1 || count == 1)
        {
            selected.Add(pool[Random.Range(0, pool.Count)]);
            return selected;
        }

        PlanetData bestA = pool[0];
        PlanetData bestB = pool[1];
        float maxPairDist = -1f;

        for (int i = 0; i < pool.Count; i++)
        {
            for (int j = i + 1; j < pool.Count; j++)
            {
                float dist = Vector2.SqrMagnitude(pool[i].transform.position - pool[j].transform.position);
                if (dist > maxPairDist)
                {
                    maxPairDist = dist;
                    bestA = pool[i];
                    bestB = pool[j];
                }
            }
        }

        if (Random.value < 0.5f)
        {
            selected.Add(bestA);
            selected.Add(bestB);
        }
        else
        {
            selected.Add(bestB);
            selected.Add(bestA);
        }

        while (selected.Count < count && selected.Count < pool.Count)
        {
            PlanetData nextFarthest = null;
            float bestMinDist = -1f;

            foreach (PlanetData candidate in pool)
            {
                if (selected.Contains(candidate))
                    continue;

                float minDistToSelected = float.MaxValue;
                foreach (PlanetData home in selected)
                {
                    float d = Vector2.SqrMagnitude(candidate.transform.position - home.transform.position);
                    if (d < minDistToSelected)
                        minDistToSelected = d;
                }

                if (minDistToSelected > bestMinDist)
                {
                    bestMinDist = minDistToSelected;
                    nextFarthest = candidate;
                }
            }

            if (nextFarthest != null)
                selected.Add(nextFarthest);
            else
                break;
        }

        return selected;
    }

    void SpawnStartingFighter(PlanetData homePlanet, int empireIndex, bool isPlayer)
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || homePlanet == null)
            return;

        GameObject prefab = gm.GetShipPrefab(ShipType.Fighter, empireIndex);
        if (prefab == null)
            return;

        Vector2 offset = Random.insideUnitCircle.normalized * 2f;

        GameObject ship = Instantiate(
            prefab,
            homePlanet.transform.position + (Vector3)offset,
            Quaternion.identity
        );

        ShipMovement movement = ship.GetComponent<ShipMovement>();
        if (movement != null)
        {
            movement.currentPlanet = homePlanet;
            movement.empireIndex = empireIndex;
            movement.isPlayerControlled = isPlayer;
        }

        if (!isPlayer && ship.GetComponent<AIShipController>() == null)
            ship.AddComponent<AIShipController>();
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

        foreach (PlanetData p in allPlanets)
            p.neighbors.Clear();

        // 1. Conectar todos los planetas cercanos dentro de connectionDistance (ordenados del mas cercano al mas lejano)
        for (int i = 0; i < allPlanets.Count; i++)
        {
            PlanetData a = allPlanets[i];
            if (a.neighbors.Count >= maxConnectionsPerPlanet)
                continue;

            List<PlanetData> candidates = new List<PlanetData>();
            for (int j = 0; j < allPlanets.Count; j++)
            {
                if (i == j) continue;
                PlanetData b = allPlanets[j];
                float dist = Vector2.Distance(a.transform.position, b.transform.position);
                if (dist <= connectionDistance)
                    candidates.Add(b);
            }

            candidates.Sort((b, c) =>
                Vector2.Distance(a.transform.position, b.transform.position)
                    .CompareTo(Vector2.Distance(a.transform.position, c.transform.position)));

            foreach (PlanetData b in candidates)
            {
                if (a.neighbors.Count >= maxConnectionsPerPlanet)
                    break;
                if (b.neighbors.Count >= maxConnectionsPerPlanet)
                    continue;

                AddBidirectionalNeighbor(a, b);
            }
        }

        // 2. Arbol de expansion minima (Prim) para garantizar que ningun planeta quede aislado si estaba lejos
        HashSet<PlanetData> connected = new HashSet<PlanetData>();
        Queue<PlanetData> queue = new Queue<PlanetData>();
        connected.Add(allPlanets[0]);
        queue.Enqueue(allPlanets[0]);

        while (queue.Count > 0)
        {
            PlanetData curr = queue.Dequeue();
            foreach (PlanetData n in curr.neighbors)
            {
                if (n != null && connected.Add(n))
                    queue.Enqueue(n);
            }
        }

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

                Queue<PlanetData> q = new Queue<PlanetData>();
                connected.Add(bestB);
                q.Enqueue(bestB);
                while (q.Count > 0)
                {
                    PlanetData curr = q.Dequeue();
                    foreach (PlanetData n in curr.neighbors)
                    {
                        if (n != null && connected.Add(n))
                            q.Enqueue(n);
                    }
                }
            }
            else
            {
                break;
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