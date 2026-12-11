using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class FighterEvasion : ShipAbility
{
    [Header("Evasion")]
    [Range(0f, 1f)]
    public float evadeChance = 0.20f;

    [Header("Sprite Feedback")]
    public Color evadeColor = new Color(0.55f, 0.95f, 1f, 1f);

    [Range(0f, 1f)]
    public float evadeAlpha = 0.28f;

    public float feedbackDuration = 0.34f;

    [Header("Exaggerated Phase-Dodge VFX")]
    [Tooltip("Distancia del quiebre lateral rapido al esquivar.")]
    public float sidestepDistance = 0.65f;
    [Tooltip("Simula un tonel volado (barrel roll) aplastando la escala en X.")]
    public bool doBarrelRollScale = true;
    [Tooltip("Lanza dos senuelos holograficos en direcciones opuestas al esquivar.")]
    public bool spawnHologramDecoys = true;
    public float decoySpreadDistance = 1.15f;
    public float decoyLifetime = 0.32f;

    AbilityFeedback feedback;

    readonly List<SpriteRenderer> shipRenderers = new List<SpriteRenderer>();
    bool colorsCached = false;

    Vector3 baseScale = Vector3.one;
    bool baseScaleCached = false;

    Coroutine evadeRoutine;
    Shader cachedSpriteShader;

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
            baseScale = transform.localScale;
            baseScaleCached = true;
        }
    }

    void CacheShipRenderers(bool force = false)
    {
        if (colorsCached && !force)
            return;

        if (evadeRoutine != null)
            return;

        shipRenderers.Clear();

        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null || renderers[i].gameObject.name == "LegibilityGlow")
                continue;

            shipRenderers.Add(renderers[i]);
        }

        colorsCached = shipRenderers.Count > 0;
    }

    public override bool TryEvadeDamage(float damage)
    {
        bool evade = Random.value < evadeChance;

        if (evade)
        {
            CacheBaseScale();
            if (!colorsCached)
                CacheShipRenderers(force: true);

            if (feedback != null)
                feedback.PlayOneShot();

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX(
                    AudioManager.Instance.evadeSound,
                    true,
                    Random.Range(1.08f, 1.24f)
                );
            }

            if (evadeRoutine != null)
            {
                StopCoroutine(evadeRoutine);
                RestoreVisuals();
            }

            evadeRoutine = StartCoroutine(PhaseDodgeRoutine());
        }

        return evade;
    }

    IEnumerator PhaseDodgeRoutine()
    {
        float sideSign = Random.value > 0.5f ? 1f : -1f;
        Vector3 lateralDir = transform.right * sideSign;

        if (spawnHologramDecoys)
        {
            SpawnHologramDecoy(lateralDir, 0.72f);
            SpawnHologramDecoy(-lateralDir, 0.55f);
        }

        SpawnPhaseRing();

        float dur = Mathf.Max(0.12f, feedbackDuration);
        float elapsed = 0f;
        Vector3 prevDodgeOffset = Vector3.zero;

        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            float dodgeCurve = Mathf.Sin(t * Mathf.PI);

            transform.position -= prevDodgeOffset;
            prevDodgeOffset = lateralDir * (sidestepDistance * dodgeCurve);
            transform.position += prevDodgeOffset;

            if (doBarrelRollScale)
            {
                float rollCos = Mathf.Cos(t * Mathf.PI * 2f);
                float widthFactor = Mathf.Lerp(0.22f, 1.18f, (rollCos + 1f) * 0.5f);
                float lengthFactor = 1f + dodgeCurve * 0.22f;

                transform.localScale = new Vector3(
                    baseScale.x * widthFactor,
                    baseScale.y * lengthFactor,
                    baseScale.z
                );
            }

            float phaseBlend = Mathf.Sin(t * Mathf.PI);
            Color phaseTint = Color.Lerp(evadeColor, Color.white, phaseBlend * 0.55f);
            phaseTint.a = Mathf.Lerp(1f, Mathf.Clamp01(evadeAlpha), phaseBlend);

            for (int i = 0; i < shipRenderers.Count; i++)
            {
                if (shipRenderers[i] == null)
                    continue;

                Color c = Color.Lerp(Color.white, phaseTint, phaseBlend);
                c.a = phaseTint.a;
                shipRenderers[i].color = c;
            }

            yield return null;
        }

        transform.position -= prevDodgeOffset;
        RestoreVisuals();
        evadeRoutine = null;
    }

    void SpawnHologramDecoy(Vector3 direction, float initialAlpha)
    {
        if (shipRenderers.Count == 0)
            return;

        SpriteRenderer sourceSr = shipRenderers[0];
        if (sourceSr == null || sourceSr.sprite == null)
            return;

        GameObject decoyObj = new GameObject("FighterEvasionDecoy");
        decoyObj.transform.position = sourceSr.transform.position;
        decoyObj.transform.rotation = sourceSr.transform.rotation;
        decoyObj.transform.localScale = sourceSr.transform.lossyScale * 1.08f;

        SpriteRenderer decoySr = decoyObj.AddComponent<SpriteRenderer>();
        decoySr.sprite = sourceSr.sprite;
        decoySr.sortingLayerID = sourceSr.sortingLayerID;
        decoySr.sortingOrder = sourceSr.sortingOrder + 1;
        decoySr.flipX = sourceSr.flipX;
        decoySr.flipY = sourceSr.flipY;

        SelfDestructAfterimage runner = decoyObj.AddComponent<SelfDestructAfterimage>();
        runner.Init(decoySr, evadeColor, initialAlpha, decoyLifetime, direction * decoySpreadDistance, 1.24f);
    }

    void SpawnPhaseRing()
    {
        GameObject ringObj = new GameObject("FighterPhaseDodgeRing");
        ringObj.transform.position = transform.position;

        LineRenderer lr = ringObj.AddComponent<LineRenderer>();
        if (cachedSpriteShader != null)
            lr.material = new Material(cachedSpriteShader);

        SpriteRenderer mainSr = shipRenderers.Count > 0 ? shipRenderers[0] : null;
        if (mainSr != null)
        {
            lr.sortingLayerID = mainSr.sortingLayerID;
            lr.sortingOrder = mainSr.sortingOrder + 2;
        }

        SelfDestructShockwaveRing ring = ringObj.AddComponent<SelfDestructShockwaveRing>();
        ring.Init(lr, null, Color.white, evadeColor, 0.15f, 1.45f, 0.16f, 0.25f);
    }

    void RestoreVisuals()
    {
        for (int i = 0; i < shipRenderers.Count; i++)
        {
            if (shipRenderers[i] != null)
                shipRenderers[i].color = Color.white;
        }

        if (baseScaleCached)
            transform.localScale = baseScale;
    }

    void OnDisable()
    {
        if (evadeRoutine != null)
        {
            StopCoroutine(evadeRoutine);
            evadeRoutine = null;
        }

        if (colorsCached)
            RestoreVisuals();
    }
}