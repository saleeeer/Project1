using UnityEngine;

public class PlanetTargetFeedback : MonoBehaviour
{
    [Header("Arrow")]
    public GameObject arrowPrefab;

    [Header("Settings")]
    public float distanceFromPlanet = 1.5f;

    [Header("Colors")]
    public Color activeTargetColor = new Color(1f, 0.92f, 0.35f, 1f);
    public Color reachableColor = Color.white;

    [Header("Animation")]
    public float moveAmount = 0.15f;
    public float moveSpeed = 3f;

    GameObject[] arrows;
    SpriteRenderer[][] arrowRenderers;
    Vector3[] originalPositions;

    PlanetData planet;

    void Awake()
    {
        planet = GetComponent<PlanetData>();

        CreateArrows();

        SetArrowsActive(false);
    }

    void Update()
    {
        if (GameManager.Instance == null || planet == null)
            return;

        int playerEmpire = GameManager.Instance.playerEmpireIndex;
        bool isShipTarget = false;

        foreach (ShipMovement ship in GameManager.Instance.allShips)
        {
            if (ship == null)
                continue;

            if (ship.empireIndex != playerEmpire)
                continue;

            if (ship.targetPlanet == planet)
            {
                isShipTarget = true;
                break;
            }
        }

        bool isReachableFromSelected = false;
        PlanetData origin = GameManager.Instance.selectedOriginPlanet;

        if (origin != null &&
            origin != planet &&
            origin.ownerEmpireIndex == playerEmpire &&
            planet.CanBeTargeted)
        {
            if (StarlaneNetwork.Instance != null)
            {
                isReachableFromSelected = StarlaneNetwork.Instance.CanTravelTo(origin, planet, playerEmpire);
            }
            else if (origin.neighbors != null && origin.neighbors.Contains(planet))
            {
                isReachableFromSelected = true;
            }
        }

        bool shouldShow = isShipTarget || isReachableFromSelected;
        SetArrowsActive(shouldShow);

        if (shouldShow)
        {
            SetArrowsColor(isShipTarget ? activeTargetColor : reachableColor);
            AnimateArrows();
        }
    }

    void CreateArrows()
    {
        if (arrowPrefab == null)
        {
            Debug.LogWarning(
                "PlanetTargetFeedback: No hay arrowPrefab asignado en " +
                gameObject.name
            );

            return;
        }

        arrows = new GameObject[4];
        arrowRenderers = new SpriteRenderer[4][];
        originalPositions = new Vector3[4];

        Vector3[] positions =
        {
            Vector3.up,
            Vector3.right,
            Vector3.down,
            Vector3.left
        };

        float[] rotations =
        {
            0f,
            270f,
            180f,
            90f
        };

        for (int i = 0; i < 4; i++)
        {
            GameObject arrow =
                Instantiate(
                    arrowPrefab,
                    transform
                );

            arrow.transform.localPosition =
                positions[i] * distanceFromPlanet;

            arrow.transform.localRotation =
                Quaternion.Euler(
                    0,
                    0,
                    rotations[i]
                );

            arrows[i] = arrow;
            arrowRenderers[i] = arrow.GetComponentsInChildren<SpriteRenderer>();
            originalPositions[i] =
                arrow.transform.localPosition;
        }
    }

    void SetArrowsColor(Color color)
    {
        if (arrowRenderers == null)
            return;

        for (int i = 0; i < arrowRenderers.Length; i++)
        {
            if (arrowRenderers[i] == null)
                continue;

            for (int j = 0; j < arrowRenderers[i].Length; j++)
            {
                if (arrowRenderers[i][j] != null)
                    arrowRenderers[i][j].color = color;
            }
        }
    }

    void AnimateArrows()
    {
        if (arrows == null)
            return;

        float offset =
            Mathf.Sin(Time.time * moveSpeed) * moveAmount;

        for (int i = 0; i < arrows.Length; i++)
        {
            if (arrows[i] == null)
                continue;

            Vector3 newPosition =
                originalPositions[i];

            if (i == 0)
            {
                newPosition.y += offset;
            }
            else if (i == 1)
            {
                newPosition.x += offset;
            }
            else if (i == 2)
            {
                newPosition.y -= offset;
            }
            else if (i == 3)
            {
                newPosition.x -= offset;
            }

            arrows[i].transform.localPosition =
                newPosition;
        }
    }

    void SetArrowsActive(bool active)
    {
        if (arrows == null)
            return;

        foreach (GameObject arrow in arrows)
        {
            if (arrow != null)
                arrow.SetActive(active);
        }
    }
}