using UnityEngine;

public class CommanderEnergyShield : ShipAbility
{
    [Header("Energy Shield")]
    public float shieldRadius = 6f;

    [Range(0.1f, 1f)]
    public float incomingDamageMultiplier = 0.65f;

    [Header("Shield Visual Scaling")]
    [Tooltip("Radio base para el cual fue disenado el prefab de la barrera.")]
    public float referenceRadius = 6f;
    [Tooltip("Ajuste fino de tamano (1 = escala exacta del prefab).")]
    public float visualScaleFactor = 1f;
    [Tooltip("Cuanto vibra/expande la barrera al reducir dano de un aliado.")]
    public float absorbPulseImpulse = 0.14f;
    public float absorbPulseCooldown = 0.18f;

    AbilityFeedback feedback;
    float lastAppliedScale = -1f;
    float lastAbsorbPulseTime = -10f;

    void Awake()
    {
        feedback = GetComponent<AbilityFeedback>();
    }

    void Start()
    {
        if (feedback != null)
        {
            float scaleMult = GetRadiusScaleMultiplier();
            lastAppliedScale = scaleMult;
            feedback.SetPersistent(true, scaleMult);
            ForceShieldAboveShip();
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(
                AudioManager.Instance.energyShieldSound
            );
        }
    }

    void Update()
    {
        if (feedback != null)
        {
            float targetScale = GetRadiusScaleMultiplier();
            if (!Mathf.Approximately(targetScale, lastAppliedScale))
            {
                lastAppliedScale = targetScale;
                feedback.SetPersistentScaleMultiplier(targetScale);
            }
        }
    }

    float GetRadiusScaleMultiplier()
    {
        float ratio = shieldRadius / Mathf.Max(0.1f, referenceRadius);
        return Mathf.Max(0.05f, ratio * visualScaleFactor);
    }

    void ForceShieldAboveShip()
    {
        SpriteRenderer shipRenderer = GetComponentInChildren<SpriteRenderer>();
        int baseOrder = shipRenderer != null ? shipRenderer.sortingOrder : 0;
        int layerId = shipRenderer != null ? shipRenderer.sortingLayerID : 0;

        foreach (Renderer r in feedback.GetComponentsInChildren<Renderer>(true))
        {
            if (r == shipRenderer) continue;
            r.sortingLayerID = layerId;
            r.sortingOrder = baseOrder + 5;
        }
    }

    public override float GetIncomingDamageMultiplier(Vector3 allyPosition)
    {
        float distance = Vector2.Distance(transform.position, allyPosition);

        if (distance <= shieldRadius)
        {
            if (feedback != null && Time.time - lastAbsorbPulseTime >= absorbPulseCooldown)
            {
                lastAbsorbPulseTime = Time.time;
                feedback.PulsePersistentScale(absorbPulseImpulse);
            }

            return incomingDamageMultiplier;
        }

        return 1f;
    }
}