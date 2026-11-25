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
    public float orbitDistance = 2f;
    public float orbitSpeed = 50f;

    [Header("Capture")]
    public float captureTime = 3f;

    public PlanetData currentPlanet;
    public PlanetData targetPlanet;

    public List<PlanetData> path = new List<PlanetData>();

    int currentIndex = 0;

    public bool isOrbiting = false;
    float orbitAngle;

    ShipCombat combat;
    ShipMovement currentTarget;

    bool isCapturing = false;

    ShipAbility ability;

    public bool HasCombatTarget => currentTarget != null;

    public bool CanReceiveFleetOrder
    {
        get
        {
            return currentPlanet != null &&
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

        ability = GetComponent<ShipAbility>();
    }

    void Start()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.RegisterShip(this);

        StartCoroutine(AssignStartingPlanet());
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

    // ================= MOVIMIENTO =================

    public void SetTarget(PlanetData newTarget)
    {
        if (currentPlanet == null || newTarget == null)
            return;

        if (isCapturing)
            return;

        if (newTarget == currentPlanet)
            return;

        if (currentPlanet.neighbors == null || !currentPlanet.neighbors.Contains(newTarget))
            return;

        targetPlanet = newTarget;

        path.Clear();
        path.Add(newTarget);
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

        Vector3 targetPos = targetNode.transform.position;
        Vector3 direction = (targetPos - transform.position).normalized;

        if (direction != Vector3.zero && currentTarget == null)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0, 0, angle);
        }

        float currentSpeed = speed * combat.GetExternalSpeedMultiplier();

        if (ability != null)
            currentSpeed *= ability.GetSpeedMultiplier();

        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPos,
            currentSpeed * Time.deltaTime
        );

        if (Vector3.Distance(transform.position, targetPos) < 0.1f)
        {
            currentPlanet = targetNode;
            isOrbiting = true;
            targetPlanet = null;
            path.Clear();

            SnapToOrbit(currentPlanet);

            if (!isCapturing && currentPlanet.ownerEmpireIndex != empireIndex)
            {
                StartCoroutine(CaptureRoutine());
            }
        }
    }

    // ================= CAPTURA =================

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

        isCapturing = true;
        float timer = 0f;

        while (timer < captureTime)
        {
            if (currentPlanet == null || currentPlanet.ownerEmpireIndex == empireIndex)
            {
                isCapturing = false;
                yield break;
            }

            // Si hay naves enemigas defendiendo el planeta, la captura se detiene hasta eliminarlas
            if (!HasEnemyShipsAtPlanet(currentPlanet))
            {
                timer += Time.deltaTime;
            }

            yield return null;
        }

        if (currentPlanet != null && currentPlanet.ownerEmpireIndex != empireIndex)
        {
            currentPlanet.SetOwner(empireIndex);

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(AudioManager.Instance.planetCaptured);
        }

        isCapturing = false;
    }

    // ================= ORBITA =================

    void Orbit()
    {
        if (currentPlanet == null)
            return;

        float currentOrbitSpeed = orbitSpeed * combat.GetExternalSpeedMultiplier();

        orbitAngle += currentOrbitSpeed * Time.deltaTime;
        float rad = orbitAngle * Mathf.Deg2Rad;

        Vector3 offset = new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0) * orbitDistance;
        transform.position = currentPlanet.transform.position + offset;

        if (currentTarget != null)
        {
            LookAt(currentTarget.transform.position);
        }
        else
        {
            Vector3 direction = new Vector3(-Mathf.Sin(rad), Mathf.Cos(rad), 0);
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
        transform.position = planet.transform.position + (Vector3)(dir * orbitDistance);
    }

    // ================= DESTROY =================

    void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.UnregisterShip(this);
    }
}