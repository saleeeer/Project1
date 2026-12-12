using UnityEngine;
using System.Collections;

public class EMPDisruptionVisual : MonoBehaviour
{
    private Coroutine empRoutine;
    private LineRenderer arcLineRenderer;
    private AbilityFeedback targetFeedback;

    void Awake()
    {
        targetFeedback = GetComponent<AbilityFeedback>();
        if (targetFeedback == null)
            targetFeedback = gameObject.AddComponent<AbilityFeedback>();
    }

    public void TriggerEMP(
        float duration,
        Color electricColor,
        Color flashColor,
        float shakeIntensity,
        float shakeDuration,
        float rotJitter,
        bool showArcs)
    {
        if (empRoutine != null)
        {
            StopCoroutine(empRoutine);
            empRoutine = null;
        }

        empRoutine = StartCoroutine(
            EMPDisruptionRoutine(
                duration,
                electricColor,
                flashColor,
                shakeIntensity,
                shakeDuration,
                rotJitter,
                showArcs
            )
        );
    }

    IEnumerator EMPDisruptionRoutine(
        float duration,
        Color electricColor,
        Color flashColor,
        float shakeIntensity,
        float shakeDuration,
        float rotJitter,
        bool showArcs)
    {
        SpawnEMPShockwaveRing(electricColor, flashColor);

        if (showArcs)
            SetupElectricArcRenderer(electricColor);

        float elapsed = 0f;
        float arcUpdateTimer = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float normalized = Mathf.Clamp01(elapsed / Mathf.Max(0.1f, duration));

            float currentShake = 0f;
            float currentRot = 0f;

            if (elapsed <= shakeDuration)
            {
                float burstT = 1f - (elapsed / Mathf.Max(0.01f, shakeDuration));
                currentShake = shakeIntensity * (0.35f + 0.65f * burstT);
                currentRot = rotJitter * burstT;
            }
            else if (Random.value < 0.22f)
            {
                currentShake = shakeIntensity * 0.35f;
                currentRot = rotJitter * 0.4f;
            }

            if (currentShake > 0f)
            {
                Vector2 rnd = Random.insideUnitCircle * currentShake;
                targetFeedback.AddLocalOffset(new Vector3(rnd.x, rnd.y, 0f));
                targetFeedback.AddRotationZOffset(Random.Range(-currentRot, currentRot));
            }

            if (elapsed <= shakeDuration)
            {
                float squashWave = Mathf.Sin(elapsed * 55f) * (1f - elapsed / shakeDuration) * 0.22f;
                targetFeedback.AddScaleMultiplier(1f + squashWave, 1f - squashWave);
            }

            bool strobeFlash = Mathf.Sin(elapsed * 48f) > 0.65f && Random.value > 0.3f;
            float tintStrength = Mathf.Lerp(0.85f, 0.35f, normalized);
            Color targetTint = strobeFlash ? flashColor : electricColor;

            targetFeedback.SetFrameTint(targetTint, tintStrength, 1f);

            if (showArcs && arcLineRenderer != null)
            {
                arcUpdateTimer -= Time.deltaTime;
                if (arcUpdateTimer <= 0f)
                {
                    arcUpdateTimer = 0.045f;
                    UpdateElectricArcs(electricColor, flashColor, 1f - normalized * 0.5f);
                }
            }

            yield return null;
        }

        if (arcLineRenderer != null)
            arcLineRenderer.enabled = false;

        empRoutine = null;
    }

    void SetupElectricArcRenderer(Color electricColor)
    {
        if (arcLineRenderer == null)
        {
            GameObject arcObj = new GameObject("EMPElectricArcs");
            arcObj.transform.SetParent(transform, false);
            arcObj.transform.localPosition = Vector3.zero;

            arcLineRenderer = arcObj.AddComponent<LineRenderer>();
            arcLineRenderer.useWorldSpace = false;
            arcLineRenderer.loop = true;
            arcLineRenderer.startWidth = 0.11f;
            arcLineRenderer.endWidth = 0.06f;

            if (targetFeedback.DefaultSpriteShader != null)
                arcLineRenderer.material = new Material(targetFeedback.DefaultSpriteShader);

            SpriteRenderer mainSr = targetFeedback.PrimaryRenderer;
            if (mainSr != null)
            {
                arcLineRenderer.sortingLayerID = mainSr.sortingLayerID;
                arcLineRenderer.sortingOrder = mainSr.sortingOrder + 3;
            }
        }

        arcLineRenderer.enabled = true;
        arcLineRenderer.startColor = electricColor;
        arcLineRenderer.endColor = electricColor;
    }

    void UpdateElectricArcs(Color electricColor, Color flashColor, float alpha)
    {
        if (arcLineRenderer == null)
            return;

        int points = 18;
        arcLineRenderer.positionCount = points;

        float baseRadius = 0.95f;
        for (int i = 0; i < points; i++)
        {
            float angle = (i / (float)points) * Mathf.PI * 2f;
            float jaggedRadius = baseRadius + Random.Range(-0.35f, 0.45f);
            arcLineRenderer.SetPosition(
                i,
                new Vector3(Mathf.Cos(angle) * jaggedRadius, Mathf.Sin(angle) * jaggedRadius, 0f)
            );
        }

        Color c = Random.value > 0.4f ? electricColor : flashColor;
        c.a = Mathf.Clamp01(alpha);
        arcLineRenderer.startColor = c;
        arcLineRenderer.endColor = c;
    }

    void SpawnEMPShockwaveRing(Color electricColor, Color flashColor)
    {
        GameObject ringObj = new GameObject("EMPImpactRing");
        ringObj.transform.position = transform.position;

        LineRenderer lr = ringObj.AddComponent<LineRenderer>();
        if (targetFeedback.DefaultSpriteShader != null)
            lr.material = new Material(targetFeedback.DefaultSpriteShader);

        SpriteRenderer mainSr = targetFeedback.PrimaryRenderer;
        if (mainSr != null)
        {
            lr.sortingLayerID = mainSr.sortingLayerID;
            lr.sortingOrder = mainSr.sortingOrder + 4;
        }

        SelfDestructShockwaveRing ring = ringObj.AddComponent<SelfDestructShockwaveRing>();
        ring.Init(lr, transform, flashColor, electricColor, 0.2f, 2.2f, 0.26f, 0.35f);
    }

    void OnDisable()
    {
        if (empRoutine != null)
        {
            StopCoroutine(empRoutine);
            empRoutine = null;
        }

        if (arcLineRenderer != null)
            arcLineRenderer.enabled = false;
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