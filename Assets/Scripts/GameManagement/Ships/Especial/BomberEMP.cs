using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class BomberEMP : ShipAbility
{
    [Header("EMP")]
    public float duration = 3f;

    [Range(0.1f, 1f)]
    public float speedMultiplier = 0.5f;

    [Range(0.1f, 1f)]
    public float attackRateMultiplier = 0.5f;

    public GameObject empImpactPrefab;

    [Header("Exaggerated EMP Hit Feedback")]
    public Color empElectricColor = new Color(0.25f, 0.92f, 1f, 1f);
    public Color empArcFlashColor = new Color(0.85f, 0.98f, 1f, 1f);
    [Tooltip("Intensidad de la sacudida inicial al recibir el EMP.")]
    public float initialShakeIntensity = 0.34f;
    [Tooltip("Duracion de la sacudida violenta inicial.")]
    public float initialShakeDuration = 0.45f;
    [Tooltip("Espasmos de rotacion (grados) por cortocircuito.")]
    public float rotationJitterAngle = 16f;
    [Tooltip("Dibuja arcos electricos saltando alrededor de la nave afectada.")]
    public bool spawnElectricArcs = true;

    public override void OnBulletHit(
        ShipCombat target,
        float damage
    )
    {
        if (target == null)
            return;

        if (empImpactPrefab != null)
        {
            GameObject effect = Instantiate(
                empImpactPrefab,
                target.transform.position,
                Quaternion.identity
            );

            effect.transform.SetParent(target.transform, true);
            Destroy(effect, duration);
        }

        target.ApplyEMP(
            duration,
            speedMultiplier,
            attackRateMultiplier
        );

        TriggerEMPTargetFeedback(target);

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(
                AudioManager.Instance.empSound,
                true,
                1.05f
            );
        }
    }

    void TriggerEMPTargetFeedback(ShipCombat target)
    {
        EMPDisruptionVisual visual = target.GetComponent<EMPDisruptionVisual>();
        if (visual == null)
            visual = target.gameObject.AddComponent<EMPDisruptionVisual>();

        visual.TriggerEMP(
            duration,
            empElectricColor,
            empArcFlashColor,
            initialShakeIntensity,
            initialShakeDuration,
            rotationJitterAngle,
            spawnElectricArcs
        );
    }
}

public class EMPDisruptionVisual : MonoBehaviour
{
    private readonly List<SpriteRenderer> shipRenderers = new List<SpriteRenderer>();
    private bool colorsCached = false;

    private Coroutine empRoutine;
    private LineRenderer arcLineRenderer;
    private Shader cachedSpriteShader;

    private Vector3 prevShakeOffset = Vector3.zero;
    private Quaternion prevRotOffset = Quaternion.identity;
    private Vector3 prevSquashMult = Vector3.one;

    void Awake()
    {
        cachedSpriteShader = Shader.Find("Sprites/Default");
        CacheRenderers();
    }

    void CacheRenderers()
    {
        if (colorsCached)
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

    public void TriggerEMP(
        float duration,
        Color electricColor,
        Color flashColor,
        float shakeIntensity,
        float shakeDuration,
        float rotJitter,
        bool showArcs)
    {
        if (!colorsCached)
            CacheRenderers();

        if (empRoutine != null)
        {
            StopCoroutine(empRoutine);
            empRoutine = null;
            RestoreVisuals();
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
        prevShakeOffset = Vector3.zero;
        prevRotOffset = Quaternion.identity;
        prevSquashMult = Vector3.one;
        float arcUpdateTimer = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float normalized = Mathf.Clamp01(elapsed / Mathf.Max(0.1f, duration));

            // Revertimos los deltas del frame anterior antes de aplicar los nuevos
            RevertFrameOffsets();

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
                prevShakeOffset = new Vector3(rnd.x, rnd.y, 0f);
                transform.localPosition += prevShakeOffset;

                float zAngle = Random.Range(-currentRot, currentRot);
                prevRotOffset = Quaternion.Euler(0f, 0f, zAngle);
                transform.localRotation *= prevRotOffset;
            }

            // Squash & stretch aditivo/multiplicativo relativo a la escala actual de la nave
            if (elapsed <= shakeDuration)
            {
                float squashWave = Mathf.Sin(elapsed * 55f) * (1f - elapsed / shakeDuration) * 0.22f;
                prevSquashMult = new Vector3(1f + squashWave, 1f - squashWave, 1f);
                Vector3 curScale = transform.localScale;
                transform.localScale = new Vector3(
                    curScale.x * prevSquashMult.x,
                    curScale.y * prevSquashMult.y,
                    curScale.z
                );
            }

            bool strobeFlash = Mathf.Sin(elapsed * 48f) > 0.65f && Random.value > 0.3f;
            float tintStrength = Mathf.Lerp(0.85f, 0.35f, normalized);
            Color targetTint = strobeFlash ? flashColor : electricColor;

            for (int i = 0; i < shipRenderers.Count; i++)
            {
                if (shipRenderers[i] == null)
                    continue;

                shipRenderers[i].color = Color.Lerp(Color.white, targetTint, tintStrength);
            }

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

        RestoreVisuals();
        empRoutine = null;
    }

    void RevertFrameOffsets()
    {
        transform.localPosition -= prevShakeOffset;
        prevShakeOffset = Vector3.zero;

        transform.localRotation *= Quaternion.Inverse(prevRotOffset);
        prevRotOffset = Quaternion.identity;

        if (prevSquashMult != Vector3.one)
        {
            Vector3 curScale = transform.localScale;
            transform.localScale = new Vector3(
                prevSquashMult.x != 0f ? curScale.x / prevSquashMult.x : curScale.x,
                prevSquashMult.y != 0f ? curScale.y / prevSquashMult.y : curScale.y,
                curScale.z
            );
            prevSquashMult = Vector3.one;
        }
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

            if (cachedSpriteShader != null)
                arcLineRenderer.material = new Material(cachedSpriteShader);

            SpriteRenderer mainSr = shipRenderers.Count > 0 ? shipRenderers[0] : null;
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
        if (cachedSpriteShader != null)
            lr.material = new Material(cachedSpriteShader);

        SpriteRenderer mainSr = shipRenderers.Count > 0 ? shipRenderers[0] : null;
        if (mainSr != null)
        {
            lr.sortingLayerID = mainSr.sortingLayerID;
            lr.sortingOrder = mainSr.sortingOrder + 4;
        }

        SelfDestructShockwaveRing ring = ringObj.AddComponent<SelfDestructShockwaveRing>();
        ring.Init(lr, transform, flashColor, electricColor, 0.2f, 2.2f, 0.26f, 0.35f);
    }

    void RestoreVisuals()
    {
        RevertFrameOffsets();

        for (int i = 0; i < shipRenderers.Count; i++)
        {
            if (shipRenderers[i] != null)
                shipRenderers[i].color = Color.white;
        }

        if (arcLineRenderer != null)
            arcLineRenderer.enabled = false;
    }

    void OnDisable()
    {
        if (empRoutine != null)
        {
            StopCoroutine(empRoutine);
            empRoutine = null;
        }

        if (colorsCached)
            RestoreVisuals();
    }
}