using UnityEngine;

public class CommanderBattleAura : ShipAbility
{
    [Header("Battle Aura")]
    public float auraRadius = 6f;

    public float damageMultiplier = 1.20f;
    public float attackRateMultiplier = 1.15f;

    [Header("Aura Visual Scaling")]
    [Tooltip("Radio base para el cual fue disenado el prefab del aura.")]
    public float referenceRadius = 6f;
    [Tooltip("Ajuste fino de tamano (1 = escala exacta del prefab).")]
    public float visualScaleFactor = 1f;
    public float buffPulseImpulse = 0.1f;
    public float buffPulseCooldown = 0.25f;

    AbilityFeedback feedback;
    float lastAppliedScale = -1f;
    float lastBuffPulseTime = -10f;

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
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(
                AudioManager.Instance.battleAuraSound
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
        float ratio = auraRadius / Mathf.Max(0.1f, referenceRadius);
        return Mathf.Max(0.05f, ratio * visualScaleFactor);
    }

    void TryPulseAura()
    {
        if (feedback != null && Time.time - lastBuffPulseTime >= buffPulseCooldown)
        {
            lastBuffPulseTime = Time.time;
            feedback.PulsePersistentScale(buffPulseImpulse);
        }
    }

    public override float GetAllyDamageMultiplier(
        Vector3 allyPosition
    )
    {
        float distance = Vector2.Distance(
            transform.position,
            allyPosition
        );

        if (distance <= auraRadius)
        {
            TryPulseAura();
            return damageMultiplier;
        }

        return 1f;
    }

    public override float GetAllyAttackRateMultiplier(
        Vector3 allyPosition
    )
    {
        float distance = Vector2.Distance(
            transform.position,
            allyPosition
        );

        if (distance <= auraRadius)
        {
            TryPulseAura();
            return attackRateMultiplier;
        }

        return 1f;
    }
}