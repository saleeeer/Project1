using UnityEngine;
using TMPro;

[RequireComponent(typeof(TMP_Text))]
public class HologramTextEffect : MonoBehaviour
{
    [Header("Hologram Color (Light Red)")]
    public Color hologramColor = new Color(1f, 0.48f, 0.52f, 1f);
    public Color scanlineHighlightColor = new Color(1f, 0.82f, 0.84f, 1f);
    public Color glowColor = new Color(1f, 0.25f, 0.32f, 0.65f);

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

    private TMP_Text tmpText;
    private Material runtimeMaterial;
    private string lastRenderedText;

    void Awake()
    {
        tmpText = GetComponent<TMP_Text>();
        SetupHologramMaterial();
    }

    void OnEnable()
    {
        if (tmpText == null)
            tmpText = GetComponent<TMP_Text>();

        tmpText.color = hologramColor;
        lastRenderedText = null;
    }

    void SetupHologramMaterial()
    {
        if (tmpText == null || tmpText.fontSharedMaterial == null)
            return;

        runtimeMaterial = new Material(tmpText.fontSharedMaterial);
        runtimeMaterial.name = tmpText.fontSharedMaterial.name + "_HologramRed";

        if (runtimeMaterial.HasProperty(ShaderUtilities.ID_GlowColor))
        {
            runtimeMaterial.EnableKeyword("GLOW_ON");
            runtimeMaterial.SetColor(ShaderUtilities.ID_GlowColor, glowColor);
            runtimeMaterial.SetFloat(ShaderUtilities.ID_GlowOffset, 0.15f);
            runtimeMaterial.SetFloat(ShaderUtilities.ID_GlowInner, 0.15f);
            runtimeMaterial.SetFloat(ShaderUtilities.ID_GlowOuter, 0.45f);
            runtimeMaterial.SetFloat(ShaderUtilities.ID_GlowPower, 0.55f);
        }

        if (runtimeMaterial.HasProperty(ShaderUtilities.ID_UnderlayColor))
        {
            runtimeMaterial.EnableKeyword("UNDERLAY_ON");
            runtimeMaterial.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(1f, 0.18f, 0.24f, 0.45f));
            runtimeMaterial.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.6f);
            runtimeMaterial.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.4f);
            runtimeMaterial.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.1f);
            runtimeMaterial.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.25f);
        }

        tmpText.fontMaterial = runtimeMaterial;
    }

    void LateUpdate()
    {
        if (tmpText == null || !tmpText.gameObject.activeInHierarchy)
            return;

        if (tmpText.color != hologramColor)
            tmpText.color = hologramColor;

        // Regenera malla limpia antes de deformar vértices
        tmpText.ForceMeshUpdate();
        TMP_TextInfo textInfo = tmpText.textInfo;

        if (textInfo == null || textInfo.characterCount == 0)
            return;

        float t = Time.unscaledTime;

        // Parpadeo global sutil de señal holográfica
        float noise = Mathf.PerlinNoise(t * flickerSpeed, transform.GetInstanceID() * 0.13f);
        float globalAlphaMult = 1f - (noise * flickerIntensity);

        // Pulso ocasional de interferencia
        if (Mathf.Sin(t * 43f) > 0.96f && Mathf.Cos(t * 17f) > 0.7f)
            globalAlphaMult *= 0.72f;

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

            // Onda vertical suave tipo proyección flotante
            float floatY = Mathf.Sin(t * verticalWaveSpeed + i * 0.35f) * verticalWaveAmplitude;

            // Micro-glitch horizontal esporádico por letra
            float glitchX = 0f;
            if (enableMicroGlitch)
            {
                float glitchHash = Mathf.PerlinNoise(i * 1.73f, Mathf.Floor(t * 18f) * 0.61f);
                if (glitchHash > (1f - glitchChancePerChar))
                {
                    glitchX = (glitchHash > (1f - glitchChancePerChar * 0.5f) ? 1f : -1f) * glitchHorizontalOffset;
                }
            }

            // Banda de escaneo (scanline) recorriendo el texto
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

    void OnDestroy()
    {
        if (runtimeMaterial != null)
            Destroy(runtimeMaterial);
    }
}