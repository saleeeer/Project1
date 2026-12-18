using UnityEngine;

public class DarkFighterAbility : ShipAbility
{
    [Header("Visual Feedback")]
    public Color infiltratorColor = new Color(0.85f, 0.15f, 1f, 1f);
    public float pulseSpeed = 8f;
    public float scalePulseAmount = 0.35f;
    public float moveThreshold = 0.001f;

    ShipMovement movement;
    Vector3 lastPosition;
    bool isMoving;

    protected override void Awake()
    {
        base.Awake();
        movement = GetComponent<ShipMovement>();
        lastPosition = transform.position;
    }

    void Start()
    {
        if (feedback != null)
        {
            feedback.SetPersistent(true, 1.35f);
            feedback.SetPersistentSortingAboveShip(-1);
        }
    }

    void Update()
    {
        float dist = Vector3.Distance(transform.position, lastPosition);
        isMoving = (movement != null && !movement.isOrbiting) || dist > moveThreshold;
        lastPosition = transform.position;

        if (isMoving && feedback != null)
        {
            float wave = (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f;
            float scaleMult = 1f + scalePulseAmount * wave;
            float colorBlend = Mathf.Lerp(0.45f, 1f, wave);

            feedback.AddScaleMultiplier(scaleMult, scaleMult);
            feedback.SetFrameTint(infiltratorColor, colorBlend, 1f);
            feedback.SetFrameGlowTint(infiltratorColor, colorBlend);
        }
    }

    public override bool CanBypassStarlanes() => true;
    public override bool CanCapturePlanets() => false;
}