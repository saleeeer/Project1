using UnityEngine;
using System.Collections;
using System.Collections.Generic;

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

    AbilityFeedback feedback;
    ShipMovement movement;

    bool wasInCombat = false;
    bool overdriveActive = false;

    readonly List<SpriteRenderer> shipRenderers = new List<SpriteRenderer>();
    readonly List<Color> originalColors = new List<Color>();
    SpriteRenderer legibilityGlowRenderer;
    Color originalGlowColor;
    bool colorsCached = false;

    Vector3 prevScaleMult = Vector3.one;
    Vector3 prevJitter = Vector3.zero;

    Coroutine overdriveVisualRoutine;
    TrailRenderer speedTrail;
    Shader cachedSpriteShader;

    void Awake()
    {
        movement = GetComponent<ShipMovement>();
        feedback = GetComponent<AbilityFeedback>();
        cachedSpriteShader = Shader.Find("Sprites/Default");
    }

    void Start()
    {
        CacheShipRenderers(force: true);
    }

    public void CacheShipRenderers(bool force = false)
    {
        if (colorsCached && !force)
            return;

        if (overdriveActive)
            return;

        shipRenderers.Clear();
        originalColors.Clear();
        legibilityGlowRenderer = null;

        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null)
                continue;

            if (renderers[i].gameObject.name == "LegibilityGlow")
            {
                legibilityGlowRenderer = renderers[i];
                originalGlowColor = renderers[i].color;
                continue;
            }

            shipRenderers.Add(renderers[i]);
            originalColors.Add(Color.white);
        }

        colorsCached = shipRenderers.Count > 0;
    }

    void Update()
    {
        if (movement == null)
            return;

        bool inCombat = movement.HasCombatTarget;

        if (inCombat && !wasInCombat)
        {
            if (Random.value < activationChance)
            {
                ActivateOverdrive();
            }
        }
        else if (!inCombat && overdriveActive)
        {
            DeactivateOverdrive();
        }

        wasInCombat = inCombat;
    }

    void ActivateOverdrive()
    {
        if (!colorsCached)
            CacheShipRenderers(force: true);

        overdriveActive = true;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(
                AudioManager.Instance.overdriveSound,
                true,
                1.14f
            );
        }

        if (feedback != null)
            feedback.PlayOneShot();

        if (overdriveVisualRoutine != null)
        {
            StopCoroutine(overdriveVisualRoutine);
            RevertFrameOffsets();
        }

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

        RestoreVisualsImmediate();
    }

    void RevertFrameOffsets()
    {
        if (prevJitter != Vector3.zero)
        {
            transform.localPosition -= prevJitter;
            prevJitter = Vector3.zero;
        }

        if (prevScaleMult != Vector3.one)
        {
            Vector3 curScale = transform.localScale;
            transform.localScale = new Vector3(
                prevScaleMult.x != 0f ? curScale.x / prevScaleMult.x : curScale.x,
                prevScaleMult.y != 0f ? curScale.y / prevScaleMult.y : curScale.y,
                curScale.z
            );
            prevScaleMult = Vector3.one;
        }
    }

    void RestoreVisualsImmediate()
    {
        RevertFrameOffsets();

        for (int i = 0; i < shipRenderers.Count; i++)
        {
            if (shipRenderers[i] != null && i < originalColors.Count)
                shipRenderers[i].color = originalColors[i];
        }

        if (legibilityGlowRenderer != null)
            legibilityGlowRenderer.color = originalGlowColor;

        SetSpeedTrail(false);
    }

    void ApplyOverdriveTint(Color c, float alpha)
    {
        c.a = Mathf.Clamp01(alpha);

        for (int i = 0; i < shipRenderers.Count; i++)
        {
            if (shipRenderers[i] != null)
                shipRenderers[i].color = c;
        }

        if (legibilityGlowRenderer != null)
        {
            Color glow = overdriveColor;
            glow.a = 0.9f;
            legibilityGlowRenderer.color = glow;
        }
    }

    void ApplyRelativeScale(float multX, float multY)
    {
        prevScaleMult = new Vector3(multX, multY, 1f);
        Vector3 curScale = transform.localScale;
        transform.localScale = new Vector3(
            curScale.x * prevScaleMult.x,
            curScale.y * prevScaleMult.y,
            curScale.z
        );
    }

    IEnumerator OverdriveVisualRoutine()
    {
        SetSpeedTrail(true);
        SpawnSonicRing();

        float targetAlpha = overdriveAlpha <= 0f ? 1f : overdriveAlpha;
        prevScaleMult = Vector3.one;
        prevJitter = Vector3.zero;

        // Fase 1: Ignicion / Punch de escala (0.18s)
        float ignitionTime = 0.18f;
        float elapsed = 0f;

        while (elapsed < ignitionTime && overdriveActive)
        {
            elapsed += Time.deltaTime;
            RevertFrameOffsets();

            float t = Mathf.Clamp01(elapsed / ignitionTime);
            float arch = Mathf.Sin(t * Mathf.PI);

            float scaleMult = Mathf.Lerp(1f, activeScaleMultiplier, t) + (ignitionPunchScale - activeScaleMultiplier) * arch;
            ApplyRelativeScale(scaleMult * 0.92f, scaleMult * 1.15f);

            Color c = Color.Lerp(overdrivePeakColor, overdriveColor, t);
            ApplyOverdriveTint(c, targetAlpha);

            yield return null;
        }

        // Fase 2: Estado activo supersonico mientras dure el combate
        float ghostTimer = 0f;

        while (overdriveActive)
        {
            RevertFrameOffsets();

            float wave = (Mathf.Sin(Time.time * 18f) + 1f) * 0.5f;

            Color c = Color.Lerp(overdriveColor, overdrivePeakColor, wave * 0.6f);
            ApplyOverdriveTint(c, targetAlpha);

            float pulse = activeScaleMultiplier + wave * 0.08f;
            ApplyRelativeScale(pulse * 0.94f, pulse * 1.12f);

            if (engineJitter > 0f)
            {
                Vector2 rnd = Random.insideUnitCircle * engineJitter;
                prevJitter = new Vector3(rnd.x, rnd.y, 0f);
                transform.localPosition += prevJitter;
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

        RestoreVisualsImmediate();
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

                if (cachedSpriteShader != null)
                    speedTrail.material = new Material(cachedSpriteShader);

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

                SpriteRenderer mainSr = shipRenderers.Count > 0 ? shipRenderers[0] : null;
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
        if (shipRenderers.Count == 0)
            return;

        SpriteRenderer sourceSr = shipRenderers[0];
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

        // Corre su propio ciclo de vida para que nunca quede congelado si la nave muere
        SelfDestructAfterimage runner = ghostObj.AddComponent<SelfDestructAfterimage>();
        runner.Init(ghostSr, overdriveColor, 0.55f, ghostLifetime, Vector3.zero, 1f);
    }

    void SpawnSonicRing()
    {
        GameObject ringObj = new GameObject("FighterOverdriveSonicRing");
        ringObj.transform.position = transform.position;

        LineRenderer lr = ringObj.AddComponent<LineRenderer>();
        if (cachedSpriteShader != null)
            lr.material = new Material(cachedSpriteShader);

        SpriteRenderer mainSr = shipRenderers.Count > 0 ? shipRenderers[0] : null;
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

        if (colorsCached)
            RestoreVisualsImmediate();
    }

    public override float GetSpeedMultiplier()
    {
        return overdriveActive ? speedMultiplier : 1f;
    }

    public override float GetAttackRateMultiplier()
    {
        return overdriveActive ? attackRateMultiplier : 1f;
    }

    public override float GetDamageMultiplier()
    {
        return overdriveActive ? damageMultiplier : 1f;
    }
}

public class SelfDestructAfterimage : MonoBehaviour
{
    SpriteRenderer sr;
    Color baseColor;
    float startAlpha;
    float lifetime;
    float elapsed;
    Vector3 startPos;
    Vector3 travelOffset;
    Vector3 startScale;
    float endScaleMult;
    bool initialized;

    public void Init(
        SpriteRenderer renderer,
        Color color,
        float initialAlpha,
        float duration,
        Vector3 moveOffset,
        float targetScaleMultiplier)
    {
        sr = renderer;
        baseColor = color;
        startAlpha = initialAlpha;
        lifetime = Mathf.Max(0.05f, duration);
        startPos = transform.position;
        travelOffset = moveOffset;
        startScale = transform.localScale;
        endScaleMult = targetScaleMultiplier;
        initialized = true;

        Color c = baseColor;
        c.a = startAlpha;
        sr.color = c;

        Destroy(gameObject, lifetime + 0.1f);
    }

    void Update()
    {
        if (!initialized || sr == null)
        {
            Destroy(gameObject);
            return;
        }

        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / lifetime);
        float easeOut = 1f - Mathf.Pow(1f - t, 3f);

        if (travelOffset != Vector3.zero)
            transform.position = startPos + travelOffset * easeOut;

        if (!Mathf.Approximately(endScaleMult, 1f))
            transform.localScale = startScale * Mathf.Lerp(1f, endScaleMult, easeOut);

        Color c = baseColor;
        c.a = Mathf.Lerp(startAlpha, 0f, t);
        sr.color = c;

        if (t >= 1f)
            Destroy(gameObject);
    }
}

public class SelfDestructShockwaveRing : MonoBehaviour
{
    LineRenderer lr;
    Transform followTarget;
    Color startColor;
    Color endColor;
    float minRadius;
    float maxRadius;
    float startWidth;
    float duration;
    float elapsed;
    Vector3 lastCenter;
    bool initialized;

    const int Segments = 30;

    public void Init(
        LineRenderer lineRenderer,
        Transform targetToFollow,
        Color colStart,
        Color colEnd,
        float radiusStart,
        float radiusEnd,
        float widthStart,
        float animDuration)
    {
        lr = lineRenderer;
        followTarget = targetToFollow;
        startColor = colStart;
        endColor = colEnd;
        minRadius = radiusStart;
        maxRadius = radiusEnd;
        startWidth = widthStart;
        duration = Mathf.Max(0.06f, animDuration);
        lastCenter = followTarget != null ? followTarget.position : transform.position;

        lr.positionCount = Segments;
        lr.loop = true;
        lr.useWorldSpace = true;
        initialized = true;

        Destroy(gameObject, duration + 0.1f);
    }

    void Update()
    {
        if (!initialized || lr == null)
        {
            Destroy(gameObject);
            return;
        }

        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / duration);
        float ease = 1f - Mathf.Pow(1f - t, 3f);

        if (followTarget != null)
            lastCenter = followTarget.position;

        float radius = Mathf.Lerp(minRadius, maxRadius, ease);
        Color c = Color.Lerp(startColor, endColor, t);
        c.a = 1f - t;

        lr.startColor = c;
        lr.endColor = c;
        float w = Mathf.Lerp(startWidth, 0.015f, t);
        lr.startWidth = w;
        lr.endWidth = w;

        for (int i = 0; i < Segments; i++)
        {
            float angle = (i / (float)Segments) * Mathf.PI * 2f;
            lr.SetPosition(i, lastCenter + new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f));
        }

        if (t >= 1f)
            Destroy(gameObject);
    }
}