using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HologramTextEffect : BaseMeshEffect
{
    [Header("Hologram Color")]
    [Tooltip("Si esta activo, respeta los cambios de color hechos por otros scripts (ej. verde/rojo en CreditsUI, EmpireStatsUI, Tooltips).")]
    public bool respectGraphicColor = true;
    public Color hologramColor = Color.white;
    public bool autoSyncEffectColors = true;
    public Color scanlineHighlightColor = new Color(1f, 1f, 1f, 1f);
    public Color glowColor = new Color(1f, 1f, 1f, 0.45f);

    [Header("Scanlines & Flicker")]
    public float scanlineSpeed = 220f;
    public float scanlineDensity = 0.18f;
    [Range(0f, 0.5f)]
    public float scanlineDimAmount = 0.26f;
    public float flickerSpeed = 19f;
    [Range(0f, 0.35f)]
    public float flickerIntensity = 0.12f;

    [Header("Micro Glitch")]
    public bool enableMicroGlitch = true;
    [Range(0f, 0.2f)]
    public float glitchChancePerChar = 0.012f;
    public float glitchHorizontalOffset = 2.2f;
    public float verticalWaveAmplitude = 0.65f;
    public float verticalWaveSpeed = 5.5f;

    [Header("Image Settings (Solo si es UI Image)")]
    [Tooltip("Cantidad de franjas horizontales para simular scanlines y glitch en una Image.")]
    [Range(8, 64)]
    public int imageScanlineSlices = 28;

    private TMP_Text tmpText;
    private Image uiImage;
    private Material runtimeMaterial;
    private Color lastInspectorColor;
    private Color lastDynamicColor;

    protected override void Awake()
    {
        base.Awake();
        tmpText = GetComponent<TMP_Text>();
        uiImage = GetComponent<Image>();

        if (!Application.isPlaying)
            return;

        if (tmpText != null)
            SetupHologramMaterial();

        Color initialColor = GetCurrentTargetColor(useGraphicFirst: respectGraphicColor);
        lastInspectorColor = hologramColor;
        ApplyColorTheme(initialColor, forceSetGraphic: !respectGraphicColor);
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (tmpText == null) tmpText = GetComponent<TMP_Text>();
        if (uiImage == null) uiImage = GetComponent<Image>();

        if (!Application.isPlaying)
            return;

        if (tmpText != null && runtimeMaterial == null)
            SetupHologramMaterial();

        Color initialColor = GetCurrentTargetColor(useGraphicFirst: respectGraphicColor);
        lastInspectorColor = hologramColor;
        ApplyColorTheme(initialColor, forceSetGraphic: !respectGraphicColor);
    }

    Color GetCurrentTargetColor(bool useGraphicFirst)
    {
        if (useGraphicFirst)
        {
            if (tmpText != null) return tmpText.color;
            if (uiImage != null) return uiImage.color;
        }
        return hologramColor;
    }

    void SetupHologramMaterial()
    {
        if (!Application.isPlaying || tmpText == null || tmpText.fontSharedMaterial == null)
            return;

        runtimeMaterial = new Material(tmpText.fontSharedMaterial);
        runtimeMaterial.name = tmpText.fontSharedMaterial.name + "_HologramDynamic";

        if (runtimeMaterial.HasProperty(ShaderUtilities.ID_GlowColor))
        {
            runtimeMaterial.EnableKeyword("GLOW_ON");
            runtimeMaterial.SetFloat(ShaderUtilities.ID_GlowOffset, 0.15f);
            runtimeMaterial.SetFloat(ShaderUtilities.ID_GlowInner, 0.15f);
            runtimeMaterial.SetFloat(ShaderUtilities.ID_GlowOuter, 0.45f);
            runtimeMaterial.SetFloat(ShaderUtilities.ID_GlowPower, 0.55f);
        }

        if (runtimeMaterial.HasProperty(ShaderUtilities.ID_UnderlayColor))
        {
            runtimeMaterial.EnableKeyword("UNDERLAY_ON");
            runtimeMaterial.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.6f);
            runtimeMaterial.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.4f);
            runtimeMaterial.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.1f);
            runtimeMaterial.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.25f);
        }

        tmpText.fontMaterial = runtimeMaterial;
    }

    public void ApplyColorTheme(Color baseColor, bool forceSetGraphic = true)
    {
        lastDynamicColor = baseColor;

        if (forceSetGraphic)
        {
            hologramColor = baseColor;
            lastInspectorColor = baseColor;

            if (tmpText != null)
                tmpText.color = baseColor;

            if (uiImage != null)
                uiImage.color = baseColor;
        }

        if (autoSyncEffectColors)
        {
            scanlineHighlightColor = Color.Lerp(baseColor, Color.white, 0.45f);
            scanlineHighlightColor.a = baseColor.a;
            glowColor = new Color(baseColor.r, baseColor.g, baseColor.b, 0.55f * baseColor.a);
        }

        if (runtimeMaterial != null)
        {
            if (runtimeMaterial.HasProperty(ShaderUtilities.ID_GlowColor))
                runtimeMaterial.SetColor(ShaderUtilities.ID_GlowColor, glowColor);

            if (runtimeMaterial.HasProperty(ShaderUtilities.ID_UnderlayColor))
            {
                Color underlay = new Color(baseColor.r * 0.45f, baseColor.g * 0.45f, baseColor.b * 0.45f, 0.45f * baseColor.a);
                runtimeMaterial.SetColor(ShaderUtilities.ID_UnderlayColor, underlay);
            }
        }
    }

    void Update()
    {
        if (!Application.isPlaying)
            return;

        // Si cambiaste hologramColor manualmente en el Inspector, lo aplicamos al texto/imagen
        if (hologramColor != lastInspectorColor)
        {
            lastInspectorColor = hologramColor;
            ApplyColorTheme(hologramColor, forceSetGraphic: true);
        }
        else if (respectGraphicColor)
        {
            // Sincronizamos glow/scanlines con el color que haya puesto CreditsUI, EmpireStatsUI o TooltipUI
            Color externalColor = GetCurrentTargetColor(useGraphicFirst: true);
            if (externalColor != lastDynamicColor)
                ApplyColorTheme(externalColor, forceSetGraphic: false);
        }

        if (uiImage != null && tmpText == null && graphic != null)
        {
            if (!respectGraphicColor && uiImage.color != hologramColor)
                uiImage.color = hologramColor;

            graphic.SetVerticesDirty();
        }
    }

    void LateUpdate()
    {
        if (!Application.isPlaying || tmpText == null || !tmpText.gameObject.activeInHierarchy)
            return;

        if (!respectGraphicColor && tmpText.color != hologramColor)
            tmpText.color = hologramColor;

        tmpText.ForceMeshUpdate();
        TMP_TextInfo textInfo = tmpText.textInfo;

        if (textInfo == null || textInfo.characterCount == 0)
            return;

        float t = Time.unscaledTime;
        float globalAlphaMult = GetGlobalFlickerAlpha(t);
        int maxVisible = tmpText.maxVisibleCharacters;

        for (int i = 0; i < textInfo.characterCount; i++)
        {
            if (i >= maxVisible)
                break;

            TMP_CharacterInfo charInfo = textInfo.characterInfo[i];
            if (!charInfo.isVisible)
                continue;

            int matIndex = charInfo.materialReferenceIndex;
            int vertIndex = charInfo.vertexIndex;

            Vector3[] vertices = textInfo.meshInfo[matIndex].vertices;
            Color32[] colors = textInfo.meshInfo[matIndex].colors32;

            float charCenterY = (vertices[vertIndex].y + vertices[vertIndex + 2].y) * 0.5f;
            float floatY = Mathf.Sin(t * verticalWaveSpeed + i * 0.35f) * verticalWaveAmplitude;

            float glitchX = 0f;
            if (enableMicroGlitch)
            {
                float glitchHash = Mathf.PerlinNoise(i * 1.73f, Mathf.Floor(t * 18f) * 0.61f);
                if (glitchHash > (1f - glitchChancePerChar))
                    glitchX = (glitchHash > (1f - glitchChancePerChar * 0.5f) ? 1f : -1f) * glitchHorizontalOffset;
            }

            float scanWave = Mathf.Sin((charCenterY * scanlineDensity) - (t * scanlineSpeed * 0.05f));
            bool isScanPeak = scanWave > 0.85f;
            float scanBrightness = isScanPeak
                ? 1.18f
                : Mathf.Lerp(1f - scanlineDimAmount, 1f, (scanWave + 1f) * 0.5f);

            Vector3 offset = new Vector3(glitchX, floatY, 0f);

            for (int v = 0; v < 4; v++)
            {
                vertices[vertIndex + v] += offset;

                Color c = colors[vertIndex + v];
                if (isScanPeak)
                    c = Color.Lerp(c, scanlineHighlightColor, 0.35f);
                else
                    c = new Color(
                        Mathf.Clamp01(c.r * scanBrightness),
                        Mathf.Clamp01(c.g * scanBrightness),
                        Mathf.Clamp01(c.b * scanBrightness),
                        c.a
                    );

                c.a *= globalAlphaMult;
                colors[vertIndex + v] = c;
            }
        }

        for (int i = 0; i < textInfo.meshInfo.Length; i++)
        {
            TMP_MeshInfo meshInfo = textInfo.meshInfo[i];
            meshInfo.mesh.vertices = meshInfo.vertices;
            meshInfo.mesh.colors32 = meshInfo.colors32;
            tmpText.UpdateGeometry(meshInfo.mesh, i);
        }
    }

    public override void ModifyMesh(VertexHelper vh)
    {
        if (!Application.isPlaying || !IsActive() || uiImage == null || tmpText != null || vh.currentVertCount == 0)
            return;

        UIVertex v0 = new UIVertex();
        UIVertex v1 = new UIVertex();
        UIVertex v2 = new UIVertex();
        UIVertex v3 = new UIVertex();

        vh.PopulateUIVertex(ref v0, 0);
        vh.PopulateUIVertex(ref v1, 1);
        vh.PopulateUIVertex(ref v2, 2);
        vh.PopulateUIVertex(ref v3, 3);

        vh.Clear();

        float t = Time.unscaledTime;
        float globalAlphaMult = GetGlobalFlickerAlpha(t);
        float floatY = Mathf.Sin(t * verticalWaveSpeed) * verticalWaveAmplitude;
        int slices = Mathf.Max(4, imageScanlineSlices);

        for (int s = 0; s < slices; s++)
        {
            float t0 = (float)s / slices;
            float t1 = (float)(s + 1) / slices;

            UIVertex bl = LerpVertex(v0, v1, t0);
            UIVertex tl = LerpVertex(v0, v1, t1);
            UIVertex tr = LerpVertex(v3, v2, t1);
            UIVertex br = LerpVertex(v3, v2, t0);

            float sliceCenterY = (bl.position.y + tl.position.y) * 0.5f;

            float glitchX = 0f;
            if (enableMicroGlitch)
            {
                float glitchHash = Mathf.PerlinNoise(s * 1.47f, Mathf.Floor(t * 18f) * 0.61f);
                if (glitchHash > (1f - glitchChancePerChar * 1.5f))
                    glitchX = (glitchHash > (1f - glitchChancePerChar * 0.75f) ? 1f : -1f) * glitchHorizontalOffset;
            }

            float scanWave = Mathf.Sin((sliceCenterY * scanlineDensity) - (t * scanlineSpeed * 0.05f));
            bool isScanPeak = scanWave > 0.85f;
            float scanBrightness = isScanPeak
                ? 1.18f
                : Mathf.Lerp(1f - scanlineDimAmount, 1f, (scanWave + 1f) * 0.5f);

            Vector3 offset = new Vector3(glitchX, floatY, 0f);

            bl = ApplyHologramToImageVertex(bl, offset, isScanPeak, scanBrightness, globalAlphaMult);
            tl = ApplyHologramToImageVertex(tl, offset, isScanPeak, scanBrightness, globalAlphaMult);
            tr = ApplyHologramToImageVertex(tr, offset, isScanPeak, scanBrightness, globalAlphaMult);
            br = ApplyHologramToImageVertex(br, offset, isScanPeak, scanBrightness, globalAlphaMult);

            int idx = vh.currentVertCount;
            vh.AddVert(bl);
            vh.AddVert(tl);
            vh.AddVert(tr);
            vh.AddVert(br);

            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx + 2, idx + 3, idx);
        }
    }

    UIVertex LerpVertex(UIVertex a, UIVertex b, float t)
    {
        UIVertex v = new UIVertex();
        v.position = Vector3.Lerp(a.position, b.position, t);
        v.uv0 = Vector4.Lerp(a.uv0, b.uv0, t);
        v.uv1 = Vector4.Lerp(a.uv1, b.uv1, t);
        v.normal = a.normal;
        v.tangent = a.tangent;
        v.color = Color32.Lerp(a.color, b.color, t);
        return v;
    }

    UIVertex ApplyHologramToImageVertex(UIVertex v, Vector3 offset, bool isScanPeak, float scanBrightness, float globalAlphaMult)
    {
        v.position += offset;
        Color c = v.color;

        if (isScanPeak)
            c = Color.Lerp(c, scanlineHighlightColor, 0.35f);
        else
            c = new Color(
                Mathf.Clamp01(c.r * scanBrightness),
                Mathf.Clamp01(c.g * scanBrightness),
                Mathf.Clamp01(c.b * scanBrightness),
                c.a
            );

        c.a *= globalAlphaMult;
        v.color = c;
        return v;
    }

    float GetGlobalFlickerAlpha(float t)
    {
        float noise = Mathf.PerlinNoise(t * flickerSpeed, transform.GetInstanceID() * 0.13f);
        float alphaMult = 1f - (noise * flickerIntensity);

        if (Mathf.Sin(t * 43f) > 0.96f && Mathf.Cos(t * 17f) > 0.7f)
            alphaMult *= 0.72f;

        return alphaMult;
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (runtimeMaterial != null)
        {
            if (Application.isPlaying)
                Destroy(runtimeMaterial);
            else
                DestroyImmediate(runtimeMaterial);
        }
    }
}