using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class AbilityFeedback : MonoBehaviour
{
    [Header("One Shot Effects")]
    public GameObject oneShotPrefab;

    [Header("Persistent Effect")]
    public GameObject persistentPrefab;

    [Header("Persistent Scale Animation")]
    public bool animatePersistentScale = true;
    [Tooltip("Tiempo en desplegarse de 0 a su escala objetivo.")]
    public float deployDuration = 0.45f;
    [Tooltip("Sobre-estiramiento al desplegarse (1.15 = 15% extra antes de asentarse).")]
    public float deployOvershoot = 1.16f;
    [Tooltip("Amplitud de respiracion continua (0.05 = +/- 5%).")]
    public float breatheAmplitude = 0.055f;
    public float breatheSpeed = 2.6f;

    [Header("Anchors")]
    public Transform effectAnchor;

    [Header("Sprite Feedback")]
    public SpriteRenderer spriteRenderer;

    // --- Caché de Renderers y Transform Base ---
    private readonly List<SpriteRenderer> shipRenderers = new List<SpriteRenderer>();
    private readonly List<Color> originalShipColors = new List<Color>();
    private SpriteRenderer legibilityGlowRenderer;
    private Color originalGlowColor = Color.white;
    private bool renderersCached = false;

    private Vector3 baseLocalScale = Vector3.one;
    private bool baseScaleCached = false;

    // --- Estado de Efecto Persistente (Auras / Escudos) ---
    private GameObject persistentInstance;
    private Vector3 basePersistentScale = Vector3.one;
    private float currentScaleMultiplier = 1f;
    private float deployProgress = 1f;
    private float reactivePulse = 0f;
    private bool persistentActive = false;

    // --- Modificadores por Frame (Evitan colisiones entre habilidades) ---
    private Vector3 frameScaleMultiplier = Vector3.one;
    private Vector3 frameWorldOffset = Vector3.zero;
    private Vector3 frameLocalOffset = Vector3.zero;
    private float frameRotationZOffset = 0f;

    private Vector3 appliedWorldOffset = Vector3.zero;
    private Vector3 appliedLocalOffset = Vector3.zero;
    private Quaternion appliedRotOffset = Quaternion.identity;

    private bool hasActiveTint = false;
    private Color currentTintColor = Color.white;
    private float currentTintAlpha = 1f;
    private bool hasActiveGlowTint = false;
    private Color currentGlowTint = Color.white;

    private Coroutine flashCoroutine;
    private Shader cachedSpriteShader;

    public Shader DefaultSpriteShader
    {
        get
        {
            if (cachedSpriteShader == null)
                cachedSpriteShader = Shader.Find("Sprites/Default");
            return cachedSpriteShader;
        }
    }

    public IReadOnlyList<SpriteRenderer> ShipRenderers
    {
        get
        {
            EnsureRenderersCached();
            return shipRenderers;
        }
    }

    public SpriteRenderer PrimaryRenderer
    {
        get
        {
            EnsureRenderersCached();
            return shipRenderers.Count > 0 ? shipRenderers[0] : spriteRenderer;
        }
    }

    void Awake()
    {
        CacheBaseScale();
        EnsureRenderersCached();

        if (persistentPrefab != null)
        {
            persistentInstance = Instantiate(
                persistentPrefab,
                GetAnchorPosition(),
                Quaternion.identity,
                transform
            );

            basePersistentScale = persistentInstance.transform.localScale;
            persistentInstance.SetActive(false);
        }
    }

    public void CacheBaseScale()
    {
        if (!baseScaleCached)
        {
            baseLocalScale = transform.localScale;
            baseScaleCached = true;
        }
    }

    public void EnsureRenderersCached(bool force = false)
    {
        if (renderersCached && !force)
            return;

        shipRenderers.Clear();
        originalShipColors.Clear();
        legibilityGlowRenderer = null;

        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            SpriteRenderer sr = renderers[i];
            if (sr == null)
                continue;

            // Ignorar el aura de legibilidad y el prefab persistente
            if (persistentInstance != null && sr.transform.IsChildOf(persistentInstance.transform))
                continue;

            if (sr.gameObject.name == "LegibilityGlow")
            {
                legibilityGlowRenderer = sr;
                originalGlowColor = sr.color;
                continue;
            }

            shipRenderers.Add(sr);
            originalShipColors.Add(sr.color);
        }

        if (spriteRenderer == null && shipRenderers.Count > 0)
            spriteRenderer = shipRenderers[0];

        renderersCached = shipRenderers.Count > 0;
    }

    void Update()
    {
        UpdatePersistentAnimation();
    }

    void LateUpdate()
    {
        ApplyFrameTransformModifiers();
        ApplyFrameColorModifiers();
    }

    void UpdatePersistentAnimation()
    {
        if (!persistentActive || persistentInstance == null || !animatePersistentScale)
            return;

        if (deployProgress < 1f)
        {
            float dur = Mathf.Max(0.05f, deployDuration);
            deployProgress = Mathf.Clamp01(deployProgress + Time.deltaTime / dur);
        }

        if (reactivePulse > 0f)
            reactivePulse = Mathf.MoveTowards(reactivePulse, 0f, Time.deltaTime * 4.5f);

        float deployMult = EvaluateDeployCurve(deployProgress);
        float breatheMult = 1f + Mathf.Sin(Time.time * breatheSpeed) * breatheAmplitude;
        float finalMult = currentScaleMultiplier * deployMult * breatheMult * (1f + reactivePulse);

        persistentInstance.transform.localScale = basePersistentScale * finalMult;
    }

    void ApplyFrameTransformModifiers()
    {
        // 1. Revertir offsets del frame anterior antes de aplicar los nuevos
        if (appliedWorldOffset != Vector3.zero)
        {
            transform.position -= appliedWorldOffset;
            appliedWorldOffset = Vector3.zero;
        }

        if (appliedLocalOffset != Vector3.zero)
        {
            transform.localPosition -= appliedLocalOffset;
            appliedLocalOffset = Vector3.zero;
        }

        if (appliedRotOffset != Quaternion.identity)
        {
            transform.localRotation *= Quaternion.Inverse(appliedRotOffset);
            appliedRotOffset = Quaternion.identity;
        }

        // 2. Aplicar escala combinada sobre la base real
        if (baseScaleCached)
        {
            transform.localScale = new Vector3(
                baseLocalScale.x * frameScaleMultiplier.x,
                baseLocalScale.y * frameScaleMultiplier.y,
                baseLocalScale.z * frameScaleMultiplier.z
            );
        }

        // 3. Aplicar nuevos offsets de posición y rotación
        if (frameWorldOffset != Vector3.zero)
        {
            transform.position += frameWorldOffset;
            appliedWorldOffset = frameWorldOffset;
        }

        if (frameLocalOffset != Vector3.zero)
        {
            transform.localPosition += frameLocalOffset;
            appliedLocalOffset = frameLocalOffset;
        }

        if (!Mathf.Approximately(frameRotationZOffset, 0f))
        {
            appliedRotOffset = Quaternion.Euler(0f, 0f, frameRotationZOffset);
            transform.localRotation *= appliedRotOffset;
        }

        // 4. Resetear acumuladores para el siguiente frame
        frameScaleMultiplier = Vector3.one;
        frameWorldOffset = Vector3.zero;
        frameLocalOffset = Vector3.zero;
        frameRotationZOffset = 0f;
    }

    void ApplyFrameColorModifiers()
    {
        if (!renderersCached)
            return;

        if (hasActiveTint)
        {
            for (int i = 0; i < shipRenderers.Count; i++)
            {
                if (shipRenderers[i] == null) continue;
                Color c = currentTintColor;
                c.a = currentTintAlpha;
                shipRenderers[i].color = c;
            }
            hasActiveTint = false;
        }
        else if (flashCoroutine == null)
        {
            for (int i = 0; i < shipRenderers.Count; i++)
            {
                if (shipRenderers[i] != null && i < originalShipColors.Count)
                    shipRenderers[i].color = originalShipColors[i];
            }
        }

        if (legibilityGlowRenderer != null)
        {
            if (hasActiveGlowTint)
            {
                legibilityGlowRenderer.color = currentGlowTint;
                hasActiveGlowTint = false;
            }
            else
            {
                legibilityGlowRenderer.color = originalGlowColor;
            }
        }
    }

    // --- API para Habilidades (Acumuladores por frame) ---

    public void AddScaleMultiplier(float multX, float multY)
    {
        frameScaleMultiplier.x *= multX;
        frameScaleMultiplier.y *= multY;
    }

    public void AddWorldOffset(Vector3 offset)
    {
        frameWorldOffset += offset;
    }

    public void AddLocalOffset(Vector3 offset)
    {
        frameLocalOffset += offset;
    }

    public void AddRotationZOffset(float zDegrees)
    {
        frameRotationZOffset += zDegrees;
    }

    public void SetFrameTint(Color targetColor, float blend, float alpha = 1f)
    {
        EnsureRenderersCached();
        Color baseRef = originalShipColors.Count > 0 ? originalShipColors[0] : Color.white;
        currentTintColor = Color.Lerp(baseRef, targetColor, Mathf.Clamp01(blend));
        currentTintAlpha = Mathf.Clamp01(alpha);
        hasActiveTint = true;
    }

    public void SetFrameGlowTint(Color glowColor, float blend)
    {
        if (legibilityGlowRenderer == null)
            return;

        currentGlowTint = Color.Lerp(originalGlowColor, glowColor, Mathf.Clamp01(blend));
        hasActiveGlowTint = true;
    }

    float EvaluateDeployCurve(float t)
    {
        if (t >= 1f) return 1f;

        if (t < 0.7f)
        {
            float p = t / 0.7f;
            float easeOut = 1f - Mathf.Pow(1f - p, 3f);
            return Mathf.Lerp(0.05f, deployOvershoot, easeOut);
        }
        else
        {
            float p = (t - 0.7f) / 0.3f;
            return Mathf.Lerp(deployOvershoot, 1f, p);
        }
    }

    public void SyncOriginalColor(Color color)
    {
        EnsureRenderersCached();
        for (int i = 0; i < originalShipColors.Count; i++)
            originalShipColors[i] = color;

        if (flashCoroutine == null)
        {
            for (int i = 0; i < shipRenderers.Count; i++)
            {
                if (shipRenderers[i] != null)
                    shipRenderers[i].color = color;
            }
        }
    }

    Vector3 GetAnchorPosition()
    {
        return effectAnchor != null ? effectAnchor.position : transform.position;
    }

    public void SetPersistent(bool active, float scaleMultiplier = 1f)
    {
        if (persistentInstance == null)
            return;

        currentScaleMultiplier = Mathf.Max(0.05f, scaleMultiplier);

        if (active)
        {
            bool wasInactive = !persistentActive;
            persistentActive = true;
            persistentInstance.SetActive(true);

            if (wasInactive && animatePersistentScale)
            {
                deployProgress = 0f;
                reactivePulse = 0f;
                persistentInstance.transform.localScale = basePersistentScale * (0.05f * currentScaleMultiplier);
            }
            else
            {
                persistentInstance.transform.localScale = basePersistentScale * currentScaleMultiplier;
            }
        }
        else
        {
            persistentActive = false;
            persistentInstance.SetActive(false);
        }
    }

    public void SetPersistentScaleMultiplier(float scaleMultiplier)
    {
        currentScaleMultiplier = Mathf.Max(0.05f, scaleMultiplier);

        if (persistentInstance != null && !animatePersistentScale)
            persistentInstance.transform.localScale = basePersistentScale * currentScaleMultiplier;
    }

    public void SetPersistentSortingAboveShip(int orderOffset = 5)
    {
        if (persistentInstance == null)
            return;

        SpriteRenderer mainSr = PrimaryRenderer;
        int baseOrder = mainSr != null ? mainSr.sortingOrder : 0;
        int layerId = mainSr != null ? mainSr.sortingLayerID : 0;

        Renderer[] renderers = persistentInstance.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
            {
                renderers[i].sortingLayerID = layerId;
                renderers[i].sortingOrder = baseOrder + orderOffset;
            }
        }
    }

    public void PulsePersistentScale(float impulse = 0.14f)
    {
        if (!persistentActive || persistentInstance == null)
            return;

        reactivePulse = Mathf.Clamp(Mathf.Max(reactivePulse, impulse), -0.35f, 0.45f);
    }

    public void PlayOneShot()
    {
        if (oneShotPrefab == null)
            return;

        GameObject effect = Instantiate(oneShotPrefab, GetAnchorPosition(), Quaternion.identity);
        Destroy(effect, 3f);
    }

    public void PlayOneShot(GameObject prefab, Vector3 position)
    {
        if (prefab == null)
            return;

        GameObject effect = Instantiate(prefab, position, Quaternion.identity);
        Destroy(effect, 3f);
    }

    public void PlaySpriteFlash(Color color, float alpha, float duration)
    {
        EnsureRenderersCached();
        if (shipRenderers.Count == 0)
            return;

        StopSpriteFlash();
        flashCoroutine = StartCoroutine(SpriteFlashRoutine(color, alpha, duration));
    }

    IEnumerator SpriteFlashRoutine(Color color, float alpha, float duration)
    {
        Color flashCol = new Color(color.r, color.g, color.b, Mathf.Clamp01(alpha));
        for (int i = 0; i < shipRenderers.Count; i++)
        {
            if (shipRenderers[i] != null)
                shipRenderers[i].color = flashCol;
        }

        yield return new WaitForSeconds(duration);

        RestoreSpriteColor();
        flashCoroutine = null;
    }

    void StopSpriteFlash()
    {
        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
            flashCoroutine = null;
        }
    }

    public void RestoreSpriteColor()
    {
        hasActiveTint = false;
        hasActiveGlowTint = false;

        for (int i = 0; i < shipRenderers.Count; i++)
        {
            if (shipRenderers[i] != null && i < originalShipColors.Count)
                shipRenderers[i].color = originalShipColors[i];
        }

        if (legibilityGlowRenderer != null)
            legibilityGlowRenderer.color = originalGlowColor;
    }

    void OnDisable()
    {
        StopSpriteFlash();
        frameScaleMultiplier = Vector3.one;
        frameWorldOffset = Vector3.zero;
        frameLocalOffset = Vector3.zero;
        frameRotationZOffset = 0f;
        ApplyFrameTransformModifiers();
        RestoreSpriteColor();
    }
}