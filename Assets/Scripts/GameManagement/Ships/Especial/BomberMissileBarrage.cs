using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class BomberMissileBarrage : ShipAbility
{
    [Header("Rapid Fire")]
    [Range(0f, 1f)]
    public float activationChance = 0.25f;

    public float attackRateMultiplier = 1.5f;
    [Tooltip("Duracion activa de la rafaga y del estado sobrecargado.")]
    public float duration = 4.5f;
    [Tooltip("Tiempo extra en el que el color se va enfriando gradualmente al terminar.")]
    public float colorCooldownDuration = 0.65f;

    [Header("Visual Feedback (Color)")]
    public Color abilityActiveColor = new Color(1f, 0.38f, 0.08f, 1f);
    public Color overdrivePeakFlashColor = new Color(1f, 0.92f, 0.55f, 1f);
    public float colorPulseSpeed = 14f;

    [Header("Exaggerated Overdrive Feedback")]
    [Tooltip("Cuanto se agranda la nave mientras dispara la rafaga (1.32 = +32%).")]
    public float overdriveScaleMultiplier = 1.32f;
    [Tooltip("Pulso extra de tamano que late durante la rafaga.")]
    public float scalePulseAmplitude = 0.1f;
    [Tooltip("Intensidad de vibracion de los motores/lanzadores.")]
    public float engineShakeIntensity = 0.14f;
    [Tooltip("Genera una estela de fuego/energia detras de la nave durante la habilidad.")]
    public bool spawnOverdriveTrail = true;

    private bool rapidFireActive = false;
    private bool visualOverdriveRunning = false;
    private Coroutine rapidFireCoroutine;
    private AbilityFeedback feedback;

    private readonly List<SpriteRenderer> shipRenderers = new List<SpriteRenderer>();
    private SpriteRenderer legibilityGlowRenderer;
    private Color originalGlowColor;
    private bool colorsCached = false;

    private Vector3 baseShipScale = Vector3.one;
    private bool baseScaleCached = false;
    private TrailRenderer overdriveTrail;
    private Shader cachedSpriteShader;

    void Awake()
    {
        feedback = GetComponent<AbilityFeedback>();
        cachedSpriteShader = Shader.Find("Sprites/Default");
        CacheBaseScale();
    }

    void Start()
    {
        CacheShipRenderers(force: true);
    }

    void CacheBaseScale()
    {
        if (!baseScaleCached)
        {
            baseShipScale = transform.localScale;
            baseScaleCached = true;
        }
    }

    public void CacheShipRenderers(bool force = false)
    {
        if (colorsCached && !force)
            return;

        // Nunca re-cachear mientras la habilidad esta pintando la nave
        if (visualOverdriveRunning)
            return;

        shipRenderers.Clear();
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
        }

        colorsCached = shipRenderers.Count > 0;
    }

    void ApplyOverdriveColor(Color targetColor, float blend)
    {
        for (int i = 0; i < shipRenderers.Count; i++)
        {
            if (shipRenderers[i] == null)
                continue;

            shipRenderers[i].color = Color.Lerp(Color.white, targetColor, blend);
        }

        if (legibilityGlowRenderer != null)
        {
            Color hotGlow = new Color(abilityActiveColor.r, abilityActiveColor.g, abilityActiveColor.b, 0.95f);
            legibilityGlowRenderer.color = Color.Lerp(originalGlowColor, hotGlow, blend);
        }
    }

    void RestoreVisualsImmediate()
    {
        for (int i = 0; i < shipRenderers.Count; i++)
        {
            if (shipRenderers[i] != null)
                shipRenderers[i].color = Color.white;
        }

        if (legibilityGlowRenderer != null)
            legibilityGlowRenderer.color = originalGlowColor;

        if (feedback != null)
            feedback.RestoreSpriteColor();

        if (baseScaleCached)
            transform.localScale = baseShipScale;

        SetOverdriveTrail(false);
        visualOverdriveRunning = false;
    }

    void SetOverdriveTrail(bool active)
    {
        if (!spawnOverdriveTrail)
            return;

        if (active)
        {
            if (overdriveTrail == null)
            {
                GameObject trailObj = new GameObject("BomberOverdriveTrail");
                trailObj.transform.SetParent(transform, false);
                trailObj.transform.localPosition = Vector3.zero;

                overdriveTrail = trailObj.AddComponent<TrailRenderer>();
                overdriveTrail.time = 0.42f;
                overdriveTrail.startWidth = 0.65f;
                overdriveTrail.endWidth = 0.02f;
                overdriveTrail.numCapVertices = 4;

                if (cachedSpriteShader != null)
                    overdriveTrail.material = new Material(cachedSpriteShader);

                Gradient grad = new Gradient();
                grad.SetKeys(
                    new[]
                    {
                        new GradientColorKey(overdrivePeakFlashColor, 0f),
                        new GradientColorKey(abilityActiveColor, 0.45f),
                        new GradientColorKey(new Color(0.7f, 0.1f, 0.02f), 1f)
                    },
                    new[]
                    {
                        new GradientAlphaKey(0.95f, 0f),
                        new GradientAlphaKey(0.65f, 0.5f),
                        new GradientAlphaKey(0f, 1f)
                    }
                );
                overdriveTrail.colorGradient = grad;

                SpriteRenderer mainSr = shipRenderers.Count > 0 ? shipRenderers[0] : null;
                if (mainSr != null)
                {
                    overdriveTrail.sortingLayerID = mainSr.sortingLayerID;
                    overdriveTrail.sortingOrder = mainSr.sortingOrder - 1;
                }
            }

            overdriveTrail.Clear();
            overdriveTrail.emitting = true;
        }
        else if (overdriveTrail != null)
        {
            overdriveTrail.emitting = false;
        }
    }

    void OnDisable()
    {
        rapidFireActive = false;

        if (rapidFireCoroutine != null)
        {
            StopCoroutine(rapidFireCoroutine);
            rapidFireCoroutine = null;
        }

        if (colorsCached)
            RestoreVisualsImmediate();
    }

    public override float GetAttackRateMultiplier()
    {
        return rapidFireActive ? attackRateMultiplier : 1f;
    }

    public override void OnBulletHit(ShipCombat target, float damage)
    {
    }

    public bool TryActivateRapidFire()
    {
        if (rapidFireActive || visualOverdriveRunning || Random.value > activationChance)
            return false;

        if (rapidFireCoroutine != null)
            StopCoroutine(rapidFireCoroutine);

        rapidFireCoroutine = StartCoroutine(RapidFireRoutine());
        return true;
    }

    private IEnumerator RapidFireRoutine()
    {
        rapidFireActive = true;
        visualOverdriveRunning = true;

        CacheBaseScale();
        if (!colorsCached)
            CacheShipRenderers(force: true);

        if (feedback != null)
            feedback.PlayOneShot();

        SetOverdriveTrail(true);
        SpawnShockwaveRing();

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(
                AudioManager.Instance.rapidFireSound,
                true,
                1.12f
            );
        }

        // Fase 1: Estallido inicial exagerado (0.22s)
        float burstTime = 0.22f;
        float elapsed = 0f;

        while (elapsed < burstTime)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / burstTime);
            float overshoot = Mathf.Sin(t * Mathf.PI) * 0.25f;

            float targetMult = Mathf.Lerp(1f, overdriveScaleMultiplier, t) + overshoot;
            transform.localScale = baseShipScale * targetMult;

            Color c = Color.Lerp(overdrivePeakFlashColor, abilityActiveColor, t);
            ApplyOverdriveColor(c, 1f);

            yield return null;
        }

        // Fase 2: Rafaga activa sostenida con pulso + vibracion de lanzadores
        float activeDuration = Mathf.Max(0.2f, duration - burstTime);
        elapsed = 0f;
        Vector3 prevShakeOffset = Vector3.zero;

        while (elapsed < activeDuration)
        {
            elapsed += Time.deltaTime;

            float pulseWave = (Mathf.Sin(Time.time * colorPulseSpeed) + 1f) * 0.5f;

            Color hotColor = Color.Lerp(abilityActiveColor, overdrivePeakFlashColor, pulseWave * 0.55f);
            ApplyOverdriveColor(hotColor, 1f);

            float scaleMult = overdriveScaleMultiplier + (pulseWave * scalePulseAmplitude);
            transform.localScale = baseShipScale * scaleMult;

            transform.localPosition -= prevShakeOffset;
            if (engineShakeIntensity > 0f)
            {
                Vector2 rnd = Random.insideUnitCircle * engineShakeIntensity;
                prevShakeOffset = new Vector3(rnd.x, rnd.y, 0f);
                transform.localPosition += prevShakeOffset;
            }
            else
            {
                prevShakeOffset = Vector3.zero;
            }

            yield return null;
        }

        transform.localPosition -= prevShakeOffset;

        // Termina el buff de cadencia, pero empieza el enfriamiento visual gradual
        rapidFireActive = false;
        SetOverdriveTrail(false);

        float cooldown = Mathf.Max(0.05f, colorCooldownDuration);
        float coolElapsed = 0f;

        while (coolElapsed < cooldown)
        {
            coolElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(coolElapsed / cooldown);
            float ease = 1f - t;

            ApplyOverdriveColor(abilityActiveColor, ease);
            transform.localScale = Vector3.Lerp(baseShipScale, baseShipScale * overdriveScaleMultiplier, ease);

            yield return null;
        }

        RestoreVisualsImmediate();
        rapidFireCoroutine = null;
    }

    private void SpawnShockwaveRing()
    {
        GameObject ringObj = new GameObject("BomberBarrageShockwave");
        ringObj.transform.position = transform.position;

        LineRenderer lr = ringObj.AddComponent<LineRenderer>();
        if (cachedSpriteShader != null)
            lr.material = new Material(cachedSpriteShader);

        SpriteRenderer mainSr = shipRenderers.Count > 0 ? shipRenderers[0] : null;
        if (mainSr != null)
        {
            lr.sortingLayerID = mainSr.sortingLayerID;
            lr.sortingOrder = mainSr.sortingOrder + 4;
        }

        SelfDestructShockwaveRing ring = ringObj.AddComponent<SelfDestructShockwaveRing>();
        ring.Init(lr, transform, overdrivePeakFlashColor, abilityActiveColor, 0.25f, 2.6f, 0.28f, 0.45f);
    }
}