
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

    private float lastAppliedScale = -1f;
    private float lastAbsorbPulseTime = -10f;

    void Start()
    {
        float scaleMult = GetRadiusScaleMultiplier();
        lastAppliedScale = scaleMult;
        feedback.SetPersistent(true, scaleMult);
        feedback.SetPersistentSortingAboveShip(5);

        if (AudioManager.Instance != null)
            PlayAbilitySound(AudioManager.Instance.energyShieldSound);
    }

    void Update()
    {
        float targetScale = GetRadiusScaleMultiplier();
        if (!Mathf.Approximately(targetScale, lastAppliedScale))
        {
            lastAppliedScale = targetScale;
            feedback.SetPersistentScaleMultiplier(targetScale);
        }
    }

    float GetRadiusScaleMultiplier()
    {
        float ratio = shieldRadius / Mathf.Max(0.1f, referenceRadius);
        return Mathf.Max(0.05f, ratio * visualScaleFactor);
    }

    public override float GetIncomingDamageMultiplier(Vector3 allyPosition)
    {
        if (Vector2.Distance(transform.position, allyPosition) <= shieldRadius)
        {
            if (Time.time - lastAbsorbPulseTime >= absorbPulseCooldown)
            {
                lastAbsorbPulseTime = Time.time;
                feedback.PulsePersistentScale(absorbPulseImpulse);
            }

            return incomingDamageMultiplier;
        }

        return 1f;
    }
}