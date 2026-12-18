using UnityEngine;

public class VisualLegibilityAura : MonoBehaviour
{
    public enum EntityKind { Ship, Planet }

    [Header("Target")]
    public EntityKind entityKind = EntityKind.Ship;

    [Header("Ship Glow Settings")]
    public float shipGlowScale = 1.65f;
    [Range(0f, 1f)] public float playerShipGlowAlpha = 0.28f;
    [Range(0f, 1f)] public float enemyShipGlowAlpha = 0.24f;

    [Header("Planet Aura & Ring Settings")]
    public float planetGlowScale = 1.55f;
    [Range(0f, 1f)] public float planetGlowAlpha = 0.35f;
    public float planetRingScale = 1.28f;
    [Range(0f, 1f)] public float planetRingAlpha = 0.75f;

    [Header("Safety Clamps")]
    public float minSpriteSize = 0.5f;
    public float maxSpriteSize = 3.0f;

    SpriteRenderer mainSr;
    SpriteRenderer glowSr;
    SpriteRenderer ringSr;

    ShipMovement shipMovement;
    PlanetData planetData;

    int capturingEmpireIndex = -1;
    float captureProgress = 0f;
    bool captureContested = false;
    float lastCaptureUpdateTime = -999f;
    int lastOwnerIndex = -999;

    float cachedBaseSize = 1f;

    static Sprite cachedGlowSprite;
    static Sprite cachedRingSprite;

    void Awake()
    {
        mainSr = GetComponentInChildren<SpriteRenderer>();
        shipMovement = GetComponent<ShipMovement>();
        planetData = GetComponent<PlanetData>();

        if (planetData != null)
        {
            entityKind = EntityKind.Planet;
            lastOwnerIndex = planetData.ownerEmpireIndex;
        }
        else if (shipMovement != null)
        {
            entityKind = EntityKind.Ship;
        }
    }

    void Start()
    {
        CacheSpriteSize();
        BuildVisualLayers();
        UpdateVisualColors();
    }

    void LateUpdate()
    {
        if (entityKind == EntityKind.Planet && planetData != null)
        {
            // Si cambio el dueno del planeta, limpiar el progreso de captura viejo
            if (planetData.ownerEmpireIndex != lastOwnerIndex)
            {
                lastOwnerIndex = planetData.ownerEmpireIndex;
                ClearCaptureProgress();
            }

            // Si nadie actualizo el progreso de captura recientemente, limpiar
            if (capturingEmpireIndex != -1 && Time.time - lastCaptureUpdateTime > 0.35f)
            {
                ClearCaptureProgress();
            }

            // Si el que capturaba ya es el dueno, limpiar
            if (capturingEmpireIndex != -1 && capturingEmpireIndex == planetData.ownerEmpireIndex)
            {
                ClearCaptureProgress();
            }
        }

        UpdateVisualColors();
    }

    void CacheSpriteSize()
    {
        float size = 1f;
        if (mainSr != null && mainSr.sprite != null)
        {
            Vector3 boundsSize = mainSr.sprite.bounds.size;
            size = Mathf.Max(boundsSize.x, boundsSize.y);
        }

        cachedBaseSize = Mathf.Clamp(size, minSpriteSize, maxSpriteSize);
    }

    public void SetCaptureProgress(int empireIndex, float progress, bool contested)
    {
        capturingEmpireIndex = empireIndex;
        captureProgress = Mathf.Clamp01(progress);
        captureContested = contested;
        lastCaptureUpdateTime = Time.time;
    }

    public void ClearCaptureProgress()
    {
        capturingEmpireIndex = -1;
        captureProgress = 0f;
        captureContested = false;
        lastCaptureUpdateTime = -999f;
    }

    void BuildVisualLayers()
    {
        int layerId = mainSr != null ? mainSr.sortingLayerID : 0;
        int baseOrder = mainSr != null ? mainSr.sortingOrder : 0;

        GameObject glowObj = new GameObject("LegibilityGlow");
        glowObj.transform.SetParent(transform, false);
        glowObj.transform.localPosition = Vector3.zero;

        float glowMult = entityKind == EntityKind.Planet ? planetGlowScale : shipGlowScale;
        glowObj.transform.localScale = Vector3.one * (cachedBaseSize * glowMult);

        glowSr = glowObj.AddComponent<SpriteRenderer>();
        glowSr.sprite = GetOrCreateGlowSprite();
        glowSr.sortingLayerID = layerId;
        glowSr.sortingOrder = baseOrder - 1;

        if (entityKind == EntityKind.Planet)
        {
            GameObject ringObj = new GameObject("PlanetOwnershipRing");
            ringObj.transform.SetParent(transform, false);
            ringObj.transform.localPosition = Vector3.zero;
            ringObj.transform.localScale = Vector3.one * (cachedBaseSize * planetRingScale);

            ringSr = ringObj.AddComponent<SpriteRenderer>();
            ringSr.sprite = GetOrCreateRingSprite();
            ringSr.sortingLayerID = layerId;
            ringSr.sortingOrder = baseOrder + 1;
        }
    }

    void UpdateVisualColors()
    {
        if (glowSr == null)
            return;

        GameManager gm = GameManager.Instance;

        if (entityKind == EntityKind.Ship && shipMovement != null)
        {
            bool isPlayer = gm != null && shipMovement.empireIndex == gm.playerEmpireIndex;
            Color c = isPlayer
                ? new Color(0.45f, 0.85f, 1f, playerShipGlowAlpha)
                : new Color(1f, 0.42f, 0.35f, enemyShipGlowAlpha);

            glowSr.color = c;
            return;
        }

        if (entityKind == EntityKind.Planet && planetData != null)
        {
            int owner = planetData.ownerEmpireIndex;
            bool isSelected = gm != null && gm.selectedOriginPlanet == planetData;

            Color ownerColor = new Color(0.55f, 0.6f, 0.68f, 1f);
            if (owner != -1 && gm != null)
                ownerColor = gm.GetEmpireColor(owner);

            Color effectiveColor = ownerColor;
            bool isBeingCaptured = capturingEmpireIndex != -1 && captureProgress > 0f && gm != null;

            if (isBeingCaptured)
            {
                Color invaderColor = gm.GetEmpireColor(capturingEmpireIndex);
                effectiveColor = Color.Lerp(ownerColor, invaderColor, captureProgress);

                if (captureContested)
                {
                    float blink = 0.5f + 0.5f * Mathf.Sin(Time.time * 10f);
                    effectiveColor = Color.Lerp(effectiveColor, new Color(1f, 0.78f, 0.25f, 1f), blink * 0.35f);
                }
            }

            Color glowCol = effectiveColor;
            float baseGlowAlpha = owner == -1 ? 0.22f : planetGlowAlpha;
            glowCol.a = isBeingCaptured ? Mathf.Lerp(baseGlowAlpha, 0.5f, captureProgress) : baseGlowAlpha;
            glowSr.color = glowCol;

            if (ringSr != null)
            {
                Color ringCol = isSelected ? Color.white : effectiveColor;
                float baseRingAlpha = owner == -1 ? 0.42f : planetRingAlpha;
                ringCol.a = isSelected
                    ? 0.95f
                    : (isBeingCaptured ? Mathf.Lerp(baseRingAlpha, 0.95f, captureProgress) : baseRingAlpha);
                ringSr.color = ringCol;

                float pulse = 1f;
                if (isSelected)
                    pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.05f;
                else if (isBeingCaptured && !captureContested)
                    pulse = 1f + Mathf.Sin(Time.time * 8f) * (0.03f * captureProgress);

                ringSr.transform.localScale = Vector3.one * (cachedBaseSize * planetRingScale * pulse);
            }
        }
    }

    static Sprite GetOrCreateGlowSprite()
    {
        if (cachedGlowSprite != null)
            return cachedGlowSprite;

        int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;

        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(1f - dist);
                alpha = alpha * alpha * (3f - 2f * alpha);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.Apply();
        cachedGlowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return cachedGlowSprite;
    }

    static Sprite GetOrCreateRingSprite()
    {
        if (cachedRingSprite != null)
            return cachedRingSprite;

        int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;

        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);

                float ringDelta = Mathf.Abs(dist - 0.88f);
                float alpha = Mathf.Clamp01(1f - (ringDelta / 0.06f));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.Apply();
        cachedRingSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return cachedRingSprite;
    }
}