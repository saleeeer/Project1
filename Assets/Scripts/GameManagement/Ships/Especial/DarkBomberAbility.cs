using UnityEngine;

public class DarkBomberAbility : ShipAbility
{
    [Header("Infection Settings")]
    [Range(0f, 1f)]
    public float infectionChance = 0.18f;
    public bool debugLogs = false;

    [Header("Audio")]
    public float infectionSoundVolume = 2.0f;

    [Header("Visual Feedback")]
    public GameObject infectionVfxPrefab;
    public Color bomberColor = new Color(0.85f, 0.1f, 1f, 1f);
    public float bomberScalePop = 1.5f;
    public float bomberEffectDuration = 0.45f;

    public Color infectedColor = new Color(0.2f, 1f, 0.2f, 1f);
    public float infectedScalePop = 2.2f;
    public float infectedEffectDuration = 0.7f;

    ShipMovement movement;
    float bomberEffectTimer = 0f;

    protected override void Awake()
    {
        base.Awake();
        movement = GetComponent<ShipMovement>();
    }

    void Update()
    {
        if (bomberEffectTimer > 0f && feedback != null)
        {
            bomberEffectTimer = Mathf.Max(0f, bomberEffectTimer - Time.deltaTime);
            float t = bomberEffectDuration > 0f
                ? 1f - (bomberEffectTimer / bomberEffectDuration)
                : 1f;

            float scaleMult = Mathf.Lerp(bomberScalePop, 1f, t);
            float blend = Mathf.Lerp(1f, 0f, t);

            feedback.AddScaleMultiplier(scaleMult, scaleMult);
            feedback.SetFrameTint(bomberColor, blend, 1f);
            feedback.SetFrameGlowTint(bomberColor, blend);
        }
    }

    public override void OnEnemyKilled(ShipMovement victim)
    {
        if (victim == null || movement == null || GameManager.Instance == null)
            return;

        float roll = Random.value;
        if (roll > infectionChance)
        {
            if (debugLogs)
                Debug.Log($"[DarkBomberAbility] Infeccion fallo por probabilidad ({roll:0.00} > {infectionChance:0.00}).");
            return;
        }

        GameManager gm = GameManager.Instance;
        if (!gm.CanSpawnShip(movement.empireIndex))
        {
            if (debugLogs)
                Debug.Log("[DarkBomberAbility] No se pudo infectar: limite de naves alcanzado (CanSpawnShip = false).");
            return;
        }

        GameObject fighterPrefab = gm.GetShipPrefab(ShipType.Fighter, movement.empireIndex);
        if (fighterPrefab == null)
        {
            if (debugLogs)
                Debug.LogWarning("[DarkBomberAbility] fighterPrefab es null para el imperio " + movement.empireIndex);
            return;
        }

        Vector3 spawnPos = victim.transform.position;
        GameObject infectedObj = Instantiate(fighterPrefab, spawnPos, victim.transform.rotation);
        ShipMovement infectedShip = infectedObj.GetComponent<ShipMovement>();

        if (infectedShip != null)
        {
            infectedShip.empireIndex = movement.empireIndex;
            infectedShip.isPlayerControlled = movement.isPlayerControlled;
            infectedShip.currentPlanet = victim.currentPlanet;
        }

        if (!movement.isPlayerControlled && infectedObj.GetComponent<AIShipController>() == null)
            infectedObj.AddComponent<AIShipController>();

        AbilityFeedback infectedFeedback = infectedObj.GetComponent<AbilityFeedback>();
        if (infectedFeedback != null)
        {
            StartCoroutine(InfectedPopRoutine(infectedFeedback));
        }

        bomberEffectTimer = bomberEffectDuration;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.infectionSound, false, 1.05f, infectionSoundVolume);

        if (feedback != null)
        {
            if (infectionVfxPrefab != null)
                feedback.PlayOneShot(infectionVfxPrefab, spawnPos);
            else if (feedback.oneShotPrefab != null)
                feedback.PlayOneShot(feedback.oneShotPrefab, spawnPos);
        }

        if (debugLogs)
            Debug.Log("[DarkBomberAbility] Nave enemiga infectada y convertida en Caza aliado.");
    }

    System.Collections.IEnumerator InfectedPopRoutine(AbilityFeedback targetFeedback)
    {
        float elapsed = 0f;

        while (elapsed < infectedEffectDuration && targetFeedback != null)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / infectedEffectDuration);

            float scaleMult = Mathf.Lerp(infectedScalePop, 1f, t);
            float blend = Mathf.Lerp(1f, 0f, t);

            targetFeedback.AddScaleMultiplier(scaleMult, scaleMult);
            targetFeedback.SetFrameTint(infectedColor, blend, 1f);
            targetFeedback.SetFrameGlowTint(infectedColor, blend);

            yield return null;
        }
    }
}