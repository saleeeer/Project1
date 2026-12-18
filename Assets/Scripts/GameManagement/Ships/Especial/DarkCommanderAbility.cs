using UnityEngine;

public class DarkCommanderAbility : ShipAbility
{
    [Header("Cloak Pulse Settings")]
    [Range(0f, 1f)]
    public float cloakChance = 0.15f;
    public float cloakDuration = 5f;
    public float cloakRadius = 4f;
    public float checkInterval = 2f;

    [Header("Visual Feedback")]
    public Color pulseColor = new Color(0.85f, 0.2f, 1f, 1f);
    public float commanderScalePop = 1.8f;
    public float pulseDuration = 0.6f;

    ShipMovement movement;
    float nextCheckTime;
    bool hasPlayedOneShot = false;
    float pulseTimer = 0f;

    protected override void Awake()
    {
        base.Awake();
        movement = GetComponent<ShipMovement>();
        nextCheckTime = Time.time + checkInterval;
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
        if (pulseTimer > 0f && feedback != null)
        {
            pulseTimer = Mathf.Max(0f, pulseTimer - Time.deltaTime);
            float t = pulseDuration > 0f
                ? 1f - (pulseTimer / pulseDuration)
                : 1f;

            float scaleMult = Mathf.Lerp(commanderScalePop, 1f, t);
            float blend = Mathf.Lerp(1f, 0f, t);

            feedback.AddScaleMultiplier(scaleMult, scaleMult);
            feedback.SetFrameTint(pulseColor, blend, 1f);
            feedback.SetFrameGlowTint(pulseColor, blend);
        }

        if (movement == null || GameManager.Instance == null)
            return;

        if (Time.time < nextCheckTime)
            return;

        nextCheckTime = Time.time + checkInterval;

        if (Random.value <= cloakChance)
        {
            TriggerCloakPulse();
        }
    }

    void TriggerCloakPulse()
    {
        int cloakedCount = 0;

        foreach (ShipMovement ally in GameManager.Instance.allShips)
        {
            if (ally == null || ally.empireIndex != movement.empireIndex)
                continue;

            float dist = Vector2.Distance(transform.position, ally.transform.position);
            if (dist <= cloakRadius)
            {
                ShipCombat allyCombat = ally.GetComponent<ShipCombat>();
                if (allyCombat != null)
                {
                    allyCombat.ApplyCloak(cloakDuration);
                    cloakedCount++;
                }
            }
        }

        if (cloakedCount > 0)
        {
            pulseTimer = pulseDuration;

            if (feedback != null && !hasPlayedOneShot)
            {
                hasPlayedOneShot = true;
                feedback.PlayOneShot();

                if (AudioManager.Instance != null)
                    PlayAbilitySound(AudioManager.Instance.cloakSound, false, 0.9f);
            }
        }
    }
}