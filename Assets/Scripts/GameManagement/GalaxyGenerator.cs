using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GalaxyGenerator : MonoBehaviour
{
    [Header("Prefabs")]
    public GameObject planetPrefab;

    [Header("Map Settings")]
    [Min(1)] public int gridWidth = 8;   // Columnas (horizontal)
    [Min(1)] public int gridHeight = 4;  // Filas (vertical)
    public Vector2 cellSpacing = new Vector2(8f, 8f); // Separacion X (horizontal) e Y (vertical)
    public bool centerGrid = true;       // Centra toda la grilla en la posicion del generador
    [Range(0f, 1f)] public float spawnChance = 0.7f;
    public Vector2 randomOffset = new Vector2(2f, 2f);

    [Header("Planet Distance")]
    public float minPlanetDistance = 3f;

    [Header("Special Planets")]
    public bool spawnAllSpecialPlanets = true;
    public float minSpecialPlanetDistance = 12f;

    [Header("Connections")]
    public float connectionDistance = 12f;
    public int maxConnectionsPerPlanet = 4;

    [Header("Planet List (For AI)")]
    public List<PlanetData> allPlanets = new List<PlanetData>();

    List<Vector3> planetPositions = new List<Vector3>();

    public static GalaxyGenerator Instance;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        GenerateGalaxy();
        AssignStartingEmpires();
        DistributeSpecialPlanets();
    }

    Vector3 GetCellWorldPosition(int x, int y)
    {
        Vector3 origin = transform.position;

        if (centerGrid)
        {
            float totalWidth = (gridWidth - 1) * cellSpacing.x;
            float totalHeight = (gridHeight - 1) * cellSpacing.y;
            origin -= new Vector3(totalWidth * 0.5f, totalHeight * 0.5f, 0f);
        }

        return origin + new Vector3(x * cellSpacing.x, y * cellSpacing.y, 0f);
    }

    void GenerateGalaxy()
    {
        planetPositions.Clear();
        allPlanets.Clear();

        for (int x = 0; x < gridWidth; x++)
        {
            for (int y = 0; y < gridHeight; y++)
            {
                if (Random.value > spawnChance)
                    continue;

                Vector3 basePosition = GetCellWorldPosition(x, y);

                Vector3 offset = new Vector3(
                    Random.Range(-randomOffset.x, randomOffset.x),
                    Random.Range(-randomOffset.y, randomOffset.y),
                    0f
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

        data.planetType = PlanetType.NeutralPlanet;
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

        List<PlanetData> chosenHomes = SelectFarthestPlanets(allPlanets, empireCount);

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

    // ================= DISTRIBUCION DE PLANETAS ESPECIALES =================

    void DistributeSpecialPlanets()
    {
        if (allPlanets == null || allPlanets.Count == 0)
            return;

        List<PlanetType> specialTypes = new List<PlanetType>
        {
            PlanetType.AstraPrime,
            PlanetType.Valkurion,
            PlanetType.Novaeon,
            PlanetType.HeliosIX,
            PlanetType.Orionis,
            PlanetType.Dominia
        };

        // Mezclar los tipos especiales para que su ubicacion varie en cada partida
        for (int i = specialTypes.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            PlanetType temp = specialTypes[i];
            specialTypes[i] = specialTypes[j];
            specialTypes[j] = temp;
        }

        // Solo candidatos neutrales sin dueno (excluye los planetas iniciales de imperios)
        List<PlanetData> neutralPool = allPlanets.FindAll(p =>
            p != null && p.ownerEmpireIndex == -1 && p.planetType == PlanetType.NeutralPlanet
        );

        if (neutralPool.Count == 0)
            return;

        // Usamos los planetas iniciales de imperios como puntos de repulsion inicial
        // para que los especiales tampoco caigan pegados a las bases de inicio
        List<PlanetData> repulsionAnchors = allPlanets.FindAll(p => p != null && p.ownerEmpireIndex != -1);

        int countToPlace = Mathf.Min(specialTypes.Count, neutralPool.Count);
        List<PlanetData> selectedSpecialSpots = SelectSpreadPlanets(
            neutralPool,
            repulsionAnchors,
            countToPlace,
            minSpecialPlanetDistance
        );

        for (int i = 0; i < selectedSpecialSpots.Count; i++)
        {
            PlanetData planet = selectedSpecialSpots[i];
            planet.planetType = specialTypes[i];
            planet.RefreshPlanetType();
        }
    }

    List<PlanetData> SelectSpreadPlanets(
        List<PlanetData> pool,
        List<PlanetData> initialAnchors,
        int count,
        float minDistance)
    {
        List<PlanetData> chosen = new List<PlanetData>();
        List<PlanetData> allOccupied = new List<PlanetData>();

        if (initialAnchors != null)
            allOccupied.AddRange(initialAnchors);

        float minDistSqr = minDistance * minDistance;

        for (int step = 0; step < count; step++)
        {
            PlanetData bestCandidate = null;
            float bestScore = -1f;

            // Primero intentamos respetar la distancia minima entre especiales
            foreach (PlanetData candidate in pool)
            {
                if (chosen.Contains(candidate))
                    continue;

                float minDistToChosenSpecial = float.MaxValue;
                foreach (PlanetData special in chosen)
                {
                    float d = Vector2.SqrMagnitude(candidate.transform.position - special.transform.position);
                    if (d < minDistToChosenSpecial)
                        minDistToChosenSpecial = d;
                }

                if (chosen.Count > 0 && minDistToChosenSpecial < minDistSqr)
                    continue;

                float minDistToAny = float.MaxValue;
                foreach (PlanetData occupied in allOccupied)
                {
                    float d = Vector2.SqrMagnitude(candidate.transform.position - occupied.transform.position);
                    if (d < minDistToAny)
                        minDistToAny = d;
                }

                // Pequeño factor aleatorio para que no siempre elija exactamente la misma celda matematica
                float score = (allOccupied.Count == 0 ? Random.value : minDistToAny) * Random.Range(0.85f, 1.15f);

                if (score > bestScore)
                {
                    bestScore = score;
                    bestCandidate = candidate;
                }
            }

            // Si el mapa es chico y ninguno cumplia minDistance, relajamos la restriccion tomando el mas lejano posible
            if (bestCandidate == null && !spawnAllSpecialPlanets)
                break;

            if (bestCandidate == null)
            {
                foreach (PlanetData candidate in pool)
                {
                    if (chosen.Contains(candidate))
                        continue;

                    float minDistToChosenSpecial = float.MaxValue;
                    foreach (PlanetData special in chosen)
                    {
                        float d = Vector2.SqrMagnitude(candidate.transform.position - special.transform.position);
                        if (d < minDistToChosenSpecial)
                            minDistToChosenSpecial = d;
                    }

                    if (minDistToChosenSpecial > bestScore)
                    {
                        bestScore = minDistToChosenSpecial;
                        bestCandidate = candidate;
                    }
                }
            }

            if (bestCandidate != null)
            {
                chosen.Add(bestCandidate);
                allOccupied.Add(bestCandidate);
            }
            else
            {
                break;
            }
        }

        return chosen;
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
        Vector3 cubeSize = new Vector3(cellSpacing.x, cellSpacing.y, 0.1f);

        for (int x = 0; x < gridWidth; x++)
        {
            for (int y = 0; y < gridHeight; y++)
            {
                Vector3 pos = GetCellWorldPosition(x, y);
                Gizmos.DrawWireCube(pos, cubeSize);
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