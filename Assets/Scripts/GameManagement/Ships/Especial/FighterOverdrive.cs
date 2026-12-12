using UnityEngine;
using System.Collections;

public class FighterOverdrive : ShipAbility
{
    [Header("Overdrive")]
    public float speedMultiplier = 1.35f;
    public float attackRateMultiplier = 1.20f;
    public float damageMultiplier = 1.15f;

    [Header("Activation Chance")]
    [Range(0f, 1f)]
    public float activationChance = 0.30f;

    [Header("Sprite Feedback")]
    public Color overdriveColor = Color.yellow;
    public Color overdrivePeakColor = new Color(1f, 0.98f, 0.72f, 1f);
    [Range(0f, 1f)]
    public float overdriveAlpha = 1f;

    [Header("Exaggerated Speed Overdrive VFX")]
    [Tooltip("Golpe de escala inicial al encender el Overdrive.")]
    public float ignitionPunchScale = 1.38f;
    [Tooltip("Estiramiento continuo de la nave mientras esta en Overdrive.")]
    public float activeScaleMultiplier = 1.18f;
    [Tooltip("Trepidacion de motor de alta frecuencia.")]
    public float engineJitter = 0.08f;
    [Tooltip("Deja siluetas fantasma detras del caza mientras se mueve.")]
    public bool spawnSpeedGhosts = true;
    public float ghostSpawnInterval = 0.075f;
    public float ghostLifetime = 0.24f;
    [Tooltip("Estela luminosa detras de la nave.")]
    public bool spawnSpeedTrail = true;

    private ShipMovement movement;
    private bool wasInCombat = false;
    private bool overdriveActive = false;

    private Coroutine overdriveVisualRoutine;
    private TrailRenderer speedTrail;

    protected override void Awake()
    {
        base.Awake();
        movement = GetComponent<ShipMovement>();
    }

    void Update()
    {
        if (movement == null)
            return;

        bool inCombat = movement.HasCombatTarget;

        if (inCombat && !wasInCombat)
        {
            if (Random.value < activationChance)
                ActivateOverdrive();
        }
        else if (!inCombat && overdriveActive)
        {
            DeactivateOverdrive();
        }

        wasInCombat = inCombat;
    }

    void ActivateOverdrive()
    {
        overdriveActive = true;

        if (AudioManager.Instance != null)
            PlayAbilitySound(AudioManager.Instance.overdriveSound, true, 1.14f);

        feedback.PlayOneShot();

        if (overdriveVisualRoutine != null)
            StopCoroutine(overdriveVisualRoutine);

        overdriveVisualRoutine = StartCoroutine(OverdriveVisualRoutine());
    }

    void DeactivateOverdrive()
    {
        overdriveActive = false;

        if (overdriveVisualRoutine != null)
        {
            StopCoroutine(overdriveVisualRoutine);
            overdriveVisualRoutine = null;
        }

        SetSpeedTrail(false);
    }

    IEnumerator OverdriveVisualRoutine()
    {
        SetSpeedTrail(true);
        SpawnSonicRing();

        float targetAlpha = overdriveAlpha <= 0f ? 1f : overdriveAlpha;
        Color glowTint = new Color(overdriveColor.r, overdriveColor.g, overdriveColor.b, 0.9f);

        // Fase 1: Ignición / Punch de escala (0.18s)
        float ignitionTime = 0.18f;
        float elapsed = 0f;

        while (elapsed < ignitionTime && overdriveActive)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / ignitionTime);
            float arch = Mathf.Sin(t * Mathf.PI);

            float scaleMult = Mathf.Lerp(1f, activeScaleMultiplier, t) + (ignitionPunchScale - activeScaleMultiplier) * arch;
            feedback.AddScaleMultiplier(scaleMult * 0.92f, scaleMult * 1.15f);

            Color c = Color.Lerp(overdrivePeakColor, overdriveColor, t);
            feedback.SetFrameTint(c, 1f, targetAlpha);
            feedback.SetFrameGlowTint(glowTint, 1f);

            yield return null;
        }

        // Fase 2: Estado activo supersónico mientras dure el combate
        float ghostTimer = 0f;

        while (overdriveActive)
        {
            float wave = (Mathf.Sin(Time.time * 18f) + 1f) * 0.5f;

            Color c = Color.Lerp(overdriveColor, overdrivePeakColor, wave * 0.6f);
            feedback.SetFrameTint(c, 1f, targetAlpha);
            feedback.SetFrameGlowTint(glowTint, 1f);

            float pulse = activeScaleMultiplier + wave * 0.08f;
            feedback.AddScaleMultiplier(pulse * 0.94f, pulse * 1.12f);

            if (engineJitter > 0f)
            {
                Vector2 rnd = Random.insideUnitCircle * engineJitter;
                feedback.AddLocalOffset(new Vector3(rnd.x, rnd.y, 0f));
            }

            if (spawnSpeedGhosts)
            {
                ghostTimer -= Time.deltaTime;
                if (ghostTimer <= 0f)
                {
                    ghostTimer = Mathf.Max(0.03f, ghostSpawnInterval);
                    SpawnAfterimageGhost();
                }
            }

            yield return null;
        }

        SetSpeedTrail(false);
        overdriveVisualRoutine = null;
    }

    void SetSpeedTrail(bool active)
    {
        if (!spawnSpeedTrail)
            return;

        if (active)
        {
            if (speedTrail == null)
            {
                GameObject trailObj = new GameObject("FighterOverdriveTrail");
                trailObj.transform.SetParent(transform, false);
                trailObj.transform.localPosition = Vector3.zero;

                speedTrail = trailObj.AddComponent<TrailRenderer>();
                speedTrail.time = 0.32f;
                speedTrail.startWidth = 0.45f;
                speedTrail.endWidth = 0.01f;
                speedTrail.numCapVertices = 4;

                if (feedback.DefaultSpriteShader != null)
                    speedTrail.material = new Material(feedback.DefaultSpriteShader);

                Gradient grad = new Gradient();
                grad.SetKeys(
                    new[]
                    {
                        new GradientColorKey(overdrivePeakColor, 0f),
                        new GradientColorKey(overdriveColor, 0.5f),
                        new GradientColorKey(new Color(1f, 0.55f, 0f), 1f)
                    },
                    new[]
                    {
                        new GradientAlphaKey(0.95f, 0f),
                        new GradientAlphaKey(0.55f, 0.55f),
                        new GradientAlphaKey(0f, 1f)
                    }
                );
                speedTrail.colorGradient = grad;

                SpriteRenderer mainSr = feedback.PrimaryRenderer;
                if (mainSr != null)
                {
                    speedTrail.sortingLayerID = mainSr.sortingLayerID;
                    speedTrail.sortingOrder = mainSr.sortingOrder - 1;
                }
            }

            speedTrail.Clear();
            speedTrail.emitting = true;
        }
        else if (speedTrail != null)
        {
            speedTrail.emitting = false;
        }
    }

    void SpawnAfterimageGhost()
    {
        SpriteRenderer sourceSr = feedback.PrimaryRenderer;
        if (sourceSr == null || sourceSr.sprite == null)
            return;

        GameObject ghostObj = new GameObject("FighterOverdriveGhost");
        ghostObj.transform.position = sourceSr.transform.position;
        ghostObj.transform.rotation = sourceSr.transform.rotation;
        ghostObj.transform.localScale = sourceSr.transform.lossyScale;

        SpriteRenderer ghostSr = ghostObj.AddComponent<SpriteRenderer>();
        ghostSr.sprite = sourceSr.sprite;
        ghostSr.sortingLayerID = sourceSr.sortingLayerID;
        ghostSr.sortingOrder = sourceSr.sortingOrder - 2;
        ghostSr.flipX = sourceSr.flipX;
        ghostSr.flipY = sourceSr.flipY;

        SelfDestructAfterimage runner = ghostObj.AddComponent<SelfDestructAfterimage>();
        runner.Init(ghostSr, overdriveColor, 0.55f, ghostLifetime, Vector3.zero, 1f);
    }

    void SpawnSonicRing()
    {
        GameObject ringObj = new GameObject("FighterOverdriveSonicRing");
        ringObj.transform.position = transform.position;

        LineRenderer lr = ringObj.AddComponent<LineRenderer>();
        if (feedback.DefaultSpriteShader != null)
            lr.material = new Material(feedback.DefaultSpriteShader);

        SpriteRenderer mainSr = feedback.PrimaryRenderer;
        if (mainSr != null)
        {
            lr.sortingLayerID = mainSr.sortingLayerID;
            lr.sortingOrder = mainSr.sortingOrder + 3;
        }

        SelfDestructShockwaveRing ring = ringObj.AddComponent<SelfDestructShockwaveRing>();
        ring.Init(lr, transform, overdrivePeakColor, overdriveColor, 0.2f, 1.9f, 0.22f, 0.28f);
    }

    void OnDisable()
    {
        overdriveActive = false;
        wasInCombat = false;

        if (overdriveVisualRoutine != null)
        {
            StopCoroutine(overdriveVisualRoutine);
            overdriveVisualRoutine = null;
        }

        SetSpeedTrail(false);
    }

    public override float GetSpeedMultiplier() => overdriveActive ? speedMultiplier : 1f;
    public override float GetAttackRateMultiplier() => overdriveActive ? attackRateMultiplier : 1f;
    public override float GetDamageMultiplier() => overdriveActive ? damageMultiplier : 1f;
}