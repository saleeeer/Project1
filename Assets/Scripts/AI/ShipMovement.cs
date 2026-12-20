using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class ShipMovement : MonoBehaviour
{
    [Header("Type")]
    public ShipType shipType;

    [Header("Stats")]
    public float speed = 10f;

    [Header("Control")]
    public bool isPlayerControlled = false;

    [Header("Empire")]
    public int empireIndex;

    [Header("Orbit")]
    public float orbitDistance = 2.2f;
    public float orbitSpeed = 45f;
    public int maxShipsPerOrbitRing = 8;

    [Header("Fleet Spacing")]
    [Tooltip("Multiplica el tamano visual del sprite para definir la distancia minima entre naves.")]
    public float spacingScale = 1.15f;

    [Header("Capture")]
    public float captureTime = 3f;

    public PlanetData currentPlanet;
    public PlanetData targetPlanet;

    public List<PlanetData> path = new List<PlanetData>();

    int currentIndex = 0;

    public bool isOrbiting = false;
    float orbitAngle;
    float visualDiameter = 1.2f;
    float flightLaneOffset;

    ShipCombat combat;
    ShipMovement currentTarget;

    bool isCapturing = false;
    bool arrivedViaBypass = false;

    ShipAbility[] abilities;

    public bool HasCombatTarget => currentTarget != null;

    public bool CanBypassStarlanes()
    {
        if (abilities == null) return false;
        for (int i = 0; i < abilities.Length; i++)
        {
            if (abilities[i] != null && abilities[i].CanBypassStarlanes())
                return true;
        }
        return false;
    }

    public bool CanCapturePlanets()
    {
        if (abilities == null) return true;
        for (int i = 0; i < abilities.Length; i++)
        {
            if (abilities[i] != null && !abilities[i].CanCapturePlanets())
                return false;
        }
        return true;
    }

    public bool CanReceiveFleetOrder
    {
        get
        {
            bool allowedPlanet = currentPlanet != null &&
                                 (currentPlanet.ownerEmpireIndex == empireIndex ||
                                  (CanBypassStarlanes() && currentPlanet.ownerEmpireIndex == -1));

            return allowedPlanet &&
                   isOrbiting &&
                   !isCapturing &&
                   path.Count == 0;
        }
    }

    void Awake()
    {
        combat = GetComponent<ShipCombat>();

        if (combat == null)
            combat = gameObject.AddComponent<ShipCombat>();

        abilities = GetComponents<ShipAbility>();
        flightLaneOffset = Random.Range(-1.4f, 1.4f);
    }

    void Start()
    {
        CacheVisualSize();

        if (GameManager.Instance != null)
            GameManager.Instance.RegisterShip(this);

        StartCoroutine(AssignStartingPlanet());
    }

    void CacheVisualSize()
    {
        SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
        if (sr != null)
        {
            float maxBound = Mathf.Max(sr.bounds.size.x, sr.bounds.size.y);
            if (maxBound > 0.05f)
                visualDiameter = maxBound;
        }
    }

    float GetMinSpacing()
    {
        return Mathf.Max(0.8f, visualDiameter * Mathf.Max(0.8f, spacingScale));
    }

    float GetAbilitySpeedMultiplier()
    {
        float mult = 1f;
        if (abilities != null)
        {
            for (int i = 0; i < abilities.Length; i++)
            {
                if (abilities[i] != null)
                    mult *= abilities[i].GetSpeedMultiplier();
            }
        }
        return mult;
    }

    IEnumerator AssignStartingPlanet()
    {
        yield return null;

        if (currentPlanet == null)
        {
            PlanetData[] planets = FindObjectsOfType<PlanetData>();
            float minDist = Mathf.Infinity;
            PlanetData closest = null;

            foreach (PlanetData p in planets)
            {
                float dist = Vector2.Distance(transform.position, p.transform.position);
                if (dist < minDist)
                {
                    minDist = dist;
                    closest = p;
                }
            }

            currentPlanet = closest;
        }

        if (currentPlanet != null && path.Count == 0)
        {
            SnapToOrbit(currentPlanet);
            isOrbiting = true;
        }
    }

    void Update()
    {
        HandleCombat();

        if (isOrbiting)
            Orbit();
        else
            Move();
    }

    // ================= COMBATE =================

    void HandleCombat()
    {
        currentTarget = null;
        float closestDistance = Mathf.Infinity;

        if (GameManager.Instance == null)
            return;

        foreach (ShipMovement other in GameManager.Instance.allShips)
        {
            if (other == null || other == this || other.empireIndex == empireIndex)
                continue;

            ShipCombat otherCombat = other.GetComponent<ShipCombat>();
            if (otherCombat != null && otherCombat.IsCloaked())
                continue;

            float dist = Vector2.Distance(transform.position, other.transform.position);

            if (dist <= combat.attackRange && dist < closestDistance)
            {
                closestDistance = dist;
                currentTarget = other;
            }
        }

        if (currentTarget != null)
        {
            LookAt(currentTarget.transform.position);

            ShipCombat enemyCombat = currentTarget.GetComponent<ShipCombat>();
            if (enemyCombat != null)
                combat.TryAttack(enemyCombat);
        }
    }

    void LookAt(Vector3 target)
    {
        Vector3 dir = (target - transform.position).normalized;
        if (dir == Vector3.zero)
            return;

        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0, 0, angle);
    }

    // ================= SEPARACION FISICA EN VUELO =================

    Vector3 ComputeFlightSeparation()
    {
        if (GameManager.Instance == null)
            return Vector3.zero;

        float minSpacing = GetMinSpacing();
        Vector2 push = Vector2.zero;

        foreach (ShipMovement other in GameManager.Instance.allShips)
        {
            if (other == null || other == this)
                continue;

            Vector2 diff = (Vector2)transform.position - (Vector2)other.transform.position;
            float dist = diff.magnitude;

            if (dist < minSpacing)
            {
                if (dist < 0.001f)
                    diff = Random.insideUnitCircle.normalized;
                else
                    diff /= dist;

                float overlap = minSpacing - dist;
                push += diff * overlap;
            }
        }

        return (Vector3)push;
    }

    // ================= MOVIMIENTO =================

    public void SetTarget(PlanetData newTarget)
    {
        if (currentPlanet == null || newTarget == null)
            return;

        if (isCapturing)
            return;

        if (newTarget == currentPlanet)
            return;

        bool canBypass = CanBypassStarlanes();

        // Bloqueo normal: no puede irse hasta capturar el planeta en el que esta (salvo infiltrador en neutral)
        if (currentPlanet.ownerEmpireIndex != empireIndex &&
            !(canBypass && currentPlanet.ownerEmpireIndex == -1))
            return;

        List<PlanetData> computedPath = null;
        bool usedBypass = false;

        // Habilidad Caza Dark Ones: ir a cualquier planeta libre/neutral sin rutas
        if (canBypass && newTarget.ownerEmpireIndex == -1 && newTarget.CanBeTargeted)
        {
            computedPath = new List<PlanetData> { newTarget };

            // Solo se considera bypass si NO es un vecino directo / conectado por ruta normal
            bool isNormalNeighbor = currentPlanet.neighbors != null && currentPlanet.neighbors.Contains(newTarget);
            usedBypass = !isNormalNeighbor;
        }
        else if (StarlaneNetwork.Instance != null)
        {
            computedPath = StarlaneNetwork.Instance.FindPath(currentPlanet, newTarget, empireIndex);
        }
        else if (currentPlanet.neighbors != null && currentPlanet.neighbors.Contains(newTarget))
        {
            computedPath = new List<PlanetData> { newTarget };
        }

        if (computedPath == null || computedPath.Count == 0)
            return;

        targetPlanet = newTarget;
        arrivedViaBypass = usedBypass;
        flightLaneOffset = Random.Range(-1.4f, 1.4f);

        path.Clear();
        path.AddRange(computedPath);
        currentIndex = 0;
        isOrbiting = false;
    }

    void Move()
    {
        if (path == null || path.Count == 0 || currentIndex >= path.Count)
            return;

        PlanetData targetNode = path[currentIndex];
        if (targetNode == null)
            return;

        Vector3 planetCenter = targetNode.transform.position;
        Vector3 toPlanet = planetCenter - transform.position;
        float distToPlanet = toPlanet.magnitude;

        Vector3 forwardDir = distToPlanet > 0.001f ? toPlanet / distToPlanet : Vector3.right;
        Vector3 perpendicular = new Vector3(-forwardDir.y, forwardDir.x, 0f);

        float minSpacing = GetMinSpacing();
        float laneSpread = flightLaneOffset * minSpacing;
        float formationFade = Mathf.Clamp01((distToPlanet - orbitDistance) / 2.5f);
        Vector3 desiredTarget = planetCenter + perpendicular * (laneSpread * formationFade);

        Vector3 moveDir = (desiredTarget - transform.position).normalized;

        float currentSpeed = speed * combat.GetExternalSpeedMultiplier() * GetAbilitySpeedMultiplier();

        Vector3 separationPush = ComputeFlightSeparation();
        Vector3 step = (moveDir * currentSpeed + separationPush * 6f) * Time.deltaTime;

        if (step.sqrMagnitude > 0.00001f && currentTarget == null)
        {
            float angle = Mathf.Atan2(step.y, step.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0, 0, angle);
        }

        transform.position += step;

        if (Vector3.Distance(transform.position, planetCenter) <= orbitDistance * 0.9f)
        {
            currentPlanet = targetNode;
            currentIndex++;

            if (currentIndex < path.Count)
                return;

            isOrbiting = true;
            targetPlanet = null;
            path.Clear();
            currentIndex = 0;

            SnapToOrbit(currentPlanet);

            if (!isCapturing &&
                currentPlanet.ownerEmpireIndex != empireIndex &&
                CanCapturePlanets() &&
                !arrivedViaBypass)
            {
                StartCoroutine(CaptureRoutine());
            }
        }
    }

    // ================= CAPTURA CON TRANSICION DE AURA =================

    bool HasEnemyShipsAtPlanet(PlanetData planet)
    {
        if (GameManager.Instance == null || planet == null)
            return false;

        foreach (ShipMovement other in GameManager.Instance.allShips)
        {
            if (other == null || other.empireIndex == empireIndex)
                continue;

            if (other.currentPlanet == planet && other.isOrbiting)
                return true;
        }

        return false;
    }

    IEnumerator CaptureRoutine()
    {
        if (currentPlanet == null)
            yield break;

        PlanetData targetCapturePlanet = currentPlanet;
        VisualLegibilityAura planetAura = targetCapturePlanet.GetComponent<VisualLegibilityAura>();

        isCapturing = true;
        float timer = 0f;

        while (timer < captureTime)
        {
            if (targetCapturePlanet == null ||
                currentPlanet != targetCapturePlanet ||
                !isOrbiting ||
                targetCapturePlanet.ownerEmpireIndex == empireIndex)
            {
                if (planetAura != null)
                    planetAura.ClearCaptureProgress();

                isCapturing = false;
                yield break;
            }

            bool contested = HasEnemyShipsAtPlanet(targetCapturePlanet);
            if (!contested)
            {
                timer += Time.deltaTime;
            }

            float progress = Mathf.Clamp01(timer / Mathf.Max(0.01f, captureTime));
            if (planetAura != null)
                planetAura.SetCaptureProgress(empireIndex, progress, contested);

            yield return null;
        }

        if (planetAura != null)
            planetAura.ClearCaptureProgress();

        if (targetCapturePlanet != null && targetCapturePlanet.ownerEmpireIndex != empireIndex)
        {
            targetCapturePlanet.SetOwner(empireIndex);

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(AudioManager.Instance.planetCaptured, true, 1f);
        }

        isCapturing = false;
    }

    // ================= ORBITA EN ANILLOS EQUIDISTANTES =================

    void GetOrbitSlotInfo(PlanetData planet, out int slotIndex, out int totalInPlanet)
    {
        slotIndex = 0;
        totalInPlanet = 1;

        if (GameManager.Instance == null || planet == null)
            return;

        int index = 0;
        int total = 0;

        for (int i = 0; i < GameManager.Instance.allShips.Count; i++)
        {
            ShipMovement s = GameManager.Instance.allShips[i];
            if (s == null || !s.isOrbiting || s.currentPlanet != planet)
                continue;

            if (s == this)
                index = total;

            total++;
        }

        slotIndex = index;
        totalInPlanet = Mathf.Max(1, total);
    }

    void Orbit()
    {
        if (currentPlanet == null)
            return;

        float currentOrbitSpeed = orbitSpeed * combat.GetExternalSpeedMultiplier() * GetAbilitySpeedMultiplier();
        float minSpacing = GetMinSpacing();

        GetOrbitSlotInfo(currentPlanet, out int slotIndex, out int totalInPlanet);

        int perRing = Mathf.Max(4, maxShipsPerOrbitRing);
        int ringIndex = slotIndex / perRing;
        int indexInRing = slotIndex % perRing;

        int shipsInThisRing = Mathf.Min(perRing, totalInPlanet - (ringIndex * perRing));
        shipsInThisRing = Mathf.Max(1, shipsInThisRing);

        float minRadiusForSpacing = (shipsInThisRing * minSpacing) / (2f * Mathf.PI);
        float baseRingRadius = Mathf.Max(orbitDistance, minRadiusForSpacing) + (ringIndex * minSpacing * 1.1f);

        float globalSweep = Time.time * currentOrbitSpeed * (ringIndex % 2 == 0 ? 1f : -0.8f);
        float slotAngleOffset = (360f / shipsInThisRing) * indexInRing;
        float desiredAngle = globalSweep + slotAngleOffset;

        orbitAngle = Mathf.LerpAngle(orbitAngle, desiredAngle, Time.deltaTime * 6f);
        float rad = orbitAngle * Mathf.Deg2Rad;

        Vector3 targetOrbitPos = currentPlanet.transform.position +
                                 new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f) * baseRingRadius;

        transform.position = Vector3.Lerp(transform.position, targetOrbitPos, Time.deltaTime * 10f);

        if (currentTarget != null)
        {
            LookAt(currentTarget.transform.position);
        }
        else
        {
            float tangentDir = ringIndex % 2 == 0 ? 1f : -1f;
            Vector3 direction = new Vector3(-Mathf.Sin(rad), Mathf.Cos(rad), 0f) * tangentDir;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0, 0, angle);
        }
    }

    // ================= ORBITA INICIAL =================

    void SnapToOrbit(PlanetData planet)
    {
        if (planet == null)
            return;

        Vector2 dir = transform.position - planet.transform.position;

        if (dir.magnitude < 0.01f)
            dir = Random.insideUnitCircle.normalized;
        else
            dir = dir.normalized;

        orbitAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        float rad = orbitAngle * Mathf.Deg2Rad;
        transform.position = planet.transform.position + new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f) * orbitDistance;
    }

    // ================= DESTROY =================

    void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.UnregisterShip(this);
    }
}