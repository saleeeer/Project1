using UnityEngine;
using System.Collections.Generic;

public class StarlaneNetwork : MonoBehaviour
{
    public static StarlaneNetwork Instance { get; private set; }

    [Header("Connection Settings")]
    public bool autoConnectByDistance = false;
    public float maxAutoConnectDistance = 12f;

    readonly List<PlanetData> allPlanets = new List<PlanetData>();

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        BuildNetwork();
    }

    public void BuildNetwork()
    {
        allPlanets.Clear();
        allPlanets.AddRange(FindObjectsOfType<PlanetData>());

        if (autoConnectByDistance)
        {
            for (int i = 0; i < allPlanets.Count; i++)
            {
                PlanetData a = allPlanets[i];
                if (a == null) continue;

                for (int j = i + 1; j < allPlanets.Count; j++)
                {
                    PlanetData b = allPlanets[j];
                    if (b == null) continue;

                    float dist = Vector2.Distance(a.transform.position, b.transform.position);
                    if (dist <= maxAutoConnectDistance)
                        LinkBidirectional(a, b);
                }
            }
        }

        for (int i = 0; i < allPlanets.Count; i++)
        {
            PlanetData a = allPlanets[i];
            if (a == null || a.neighbors == null) continue;

            for (int j = a.neighbors.Count - 1; j >= 0; j--)
            {
                PlanetData b = a.neighbors[j];
                if (b == null || b == a)
                {
                    a.neighbors.RemoveAt(j);
                    continue;
                }

                if (!b.neighbors.Contains(a))
                    b.neighbors.Add(a);
            }
        }
    }

    void LinkBidirectional(PlanetData a, PlanetData b)
    {
        if (!a.neighbors.Contains(b))
            a.neighbors.Add(b);
        if (!b.neighbors.Contains(a))
            b.neighbors.Add(a);
    }

    public bool CanTravelTo(PlanetData start, PlanetData goal, int empireIndex)
    {
        List<PlanetData> path = FindPath(start, goal, empireIndex);
        return path != null && path.Count > 0;
    }

    // ================= PATHFINDING (SOLO ATRAVIESA PLANETAS CAPTURADOS) =================

    public List<PlanetData> FindPath(PlanetData start, PlanetData goal, int empireIndex)
    {
        if (start == null || goal == null || start == goal)
            return null;

        // No puede salir desde un planeta que todavia no capturo
        if (start.ownerEmpireIndex != empireIndex)
            return null;

        if (!goal.CanBeTargeted)
            return null;

        // Vecino directo marcado
        if (start.neighbors != null && start.neighbors.Contains(goal))
            return new List<PlanetData> { goal };

        Queue<PlanetData> frontier = new Queue<PlanetData>();
        Dictionary<PlanetData, PlanetData> cameFrom = new Dictionary<PlanetData, PlanetData>();

        frontier.Enqueue(start);
        cameFrom[start] = null;

        while (frontier.Count > 0)
        {
            PlanetData current = frontier.Dequeue();

            if (current == goal)
                break;

            if (current.neighbors == null)
                continue;

            foreach (PlanetData next in current.neighbors)
            {
                if (next == null || !next.CanBeTargeted || cameFrom.ContainsKey(next))
                    continue;

                // Solo puede usar como puente planetas que ya pertenecen a su imperio
                if (next != goal && next.ownerEmpireIndex != empireIndex)
                    continue;

                frontier.Enqueue(next);
                cameFrom[next] = current;
            }
        }

        if (!cameFrom.ContainsKey(goal))
            return null;

        List<PlanetData> path = new List<PlanetData>();
        PlanetData step = goal;
        while (step != null && step != start)
        {
            path.Add(step);
            step = cameFrom[step];
        }

        path.Reverse();
        return path;
    }
}