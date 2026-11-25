using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class AIShipController : MonoBehaviour
{
    ShipMovement ship;
    public float waitBeforeAttack = 2f;
    bool isThinking = false;

    void Start()
    {
        ship = GetComponent<ShipMovement>();
    }

    void Update()
    {
        if (ship == null || ship.isPlayerControlled)
            return;

        if (ship.CanReceiveFleetOrder && !isThinking)
            StartCoroutine(Think());
    }

    IEnumerator Think()
    {
        isThinking = true;

        yield return new WaitForSeconds(waitBeforeAttack);

        if (ship != null && ship.CanReceiveFleetOrder)
        {
            PlanetData target = ChooseTarget();
            if (target != null)
                ship.SetTarget(target);
        }

        yield return new WaitForSeconds(0.5f);
        isThinking = false;
    }

    PlanetData ChooseTarget()
    {
        if (ship.currentPlanet == null || ship.currentPlanet.neighbors == null)
            return null;

        var neighbors = ship.currentPlanet.neighbors;

        // 1. Vecino neutral directo
        foreach (PlanetData p in neighbors)
        {
            if (p != null && p.ownerEmpireIndex == -1)
                return p;
        }

        // 2. Vecino enemigo directo
        foreach (PlanetData p in neighbors)
        {
            if (p != null && p.ownerEmpireIndex != ship.empireIndex)
                return p;
        }

        // 3. Si todos los vecinos son aliados, avanzar un paso hacia el frente más cercano (BFS)
        return FindNextStepToFrontline(ship.currentPlanet);
    }

    PlanetData FindNextStepToFrontline(PlanetData start)
    {
        Queue<PlanetData> queue = new Queue<PlanetData>();
        Dictionary<PlanetData, PlanetData> firstStep = new Dictionary<PlanetData, PlanetData>();
        HashSet<PlanetData> visited = new HashSet<PlanetData> { start };

        foreach (PlanetData neighbor in start.neighbors)
        {
            if (neighbor == null) continue;
            visited.Add(neighbor);
            firstStep[neighbor] = neighbor;
            queue.Enqueue(neighbor);
        }

        while (queue.Count > 0)
        {
            PlanetData current = queue.Dequeue();

            if (current.ownerEmpireIndex != ship.empireIndex)
                return firstStep[current];

            foreach (PlanetData next in current.neighbors)
            {
                if (next == null || visited.Contains(next))
                    continue;

                visited.Add(next);
                firstStep[next] = firstStep[current];
                queue.Enqueue(next);
            }
        }

        return null;
    }
}