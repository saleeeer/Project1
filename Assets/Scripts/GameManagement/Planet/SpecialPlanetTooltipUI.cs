using UnityEngine;
using TMPro;
using System.Collections;

public class SpecialPlanetTooltipUI : MonoBehaviour
{
    [Header("Panel UI")]
    public GameObject tooltipPanel;
    public TextMeshProUGUI planetNameText;
    public TextMeshProUGUI planetEffectsText;
    public TextMeshProUGUI ownerStatusText;

    [Header("Position & Offset")]
    public bool followCursor = true;
    public Vector2 cursorOffset = new Vector2(45f, 45f);

    [Header("Hologram / Virtual Screen Effect")]
    public float openDuration = 0.18f;
    public bool enableFlicker = true;
    public bool enableTextReveal = true;

    RectTransform panelRect;
    Canvas parentCanvas;
    CanvasGroup canvasGroup;

    Vector3 baseScale = Vector3.one;
    PlanetData currentPlanet;
    Coroutine openRoutine;

    void Awake()
    {
        if (tooltipPanel != null)
        {
            panelRect = tooltipPanel.GetComponent<RectTransform>();
            parentCanvas = tooltipPanel.GetComponentInParent<Canvas>();

            if (panelRect != null)
            {
                baseScale = panelRect.localScale;
                panelRect.pivot = new Vector2(0f, 1f);
            }

            canvasGroup = tooltipPanel.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
                canvasGroup = tooltipPanel.AddComponent<CanvasGroup>();

            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;

            tooltipPanel.SetActive(false);
        }
    }

    void Update()
    {
        if (tooltipPanel == null)
            return;

        if (Time.timeScale == 0f || GameManager.Instance == null)
        {
            HideTooltip();
            return;
        }

        PlanetData hoveredSpecialPlanet = GetHoveredSpecialPlanet();

        if (hoveredSpecialPlanet == null)
        {
            HideTooltip();
            return;
        }

        if (followCursor)
            UpdatePosition();

        ShowTooltip(hoveredSpecialPlanet);
    }

    PlanetData GetHoveredSpecialPlanet()
    {
        Camera cam = Camera.main;
        if (cam == null)
            return null;

        Vector3 mouseWorld = cam.ScreenToWorldPoint(Input.mousePosition);
        Vector2 point = new Vector2(mouseWorld.x, mouseWorld.y);

        Collider2D[] hits = Physics2D.OverlapPointAll(point);
        if (hits == null || hits.Length == 0)
            return null;

        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i] == null)
                continue;

            PlanetData planet = hits[i].GetComponent<PlanetData>();
            if (planet == null)
                planet = hits[i].GetComponentInParent<PlanetData>();

            if (planet != null && planet.CanBeTargeted && planet.IsSpecialPlanet())
                return planet;
        }

        return null;
    }

    void ShowTooltip(PlanetData planet)
    {
        bool isNewTarget = currentPlanet != planet || !tooltipPanel.activeSelf;
        currentPlanet = planet;

        if (!tooltipPanel.activeSelf)
            tooltipPanel.SetActive(true);

        int playerIndex = GameManager.Instance.playerEmpireIndex;
        bool isOwnedByPlayer = planet.ownerEmpireIndex == playerIndex;

        if (planetNameText != null)
            planetNameText.text = planet.GetDisplayName();

        if (ownerStatusText != null)
        {
            if (isOwnedByPlayer)
            {
                ownerStatusText.text = "BAJO TU CONTROL";
                ownerStatusText.color = new Color(0.4f, 1f, 0.5f);
            }
            else if (planet.ownerEmpireIndex == -1)
            {
                ownerStatusText.text = "SIN CONQUISTAR";
                ownerStatusText.color = new Color(0.8f, 0.8f, 0.8f);
            }
            else
            {
                ownerStatusText.text = "CONTROLADO POR RIVAL";
                ownerStatusText.color = new Color(1f, 0.45f, 0.45f);
            }
        }

        if (planetEffectsText != null)
            planetEffectsText.text = planet.GetTooltipDescription(isOwnedByPlayer);

        if (isNewTarget)
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(AudioManager.Instance.tooltipOpen, true);

            if (openRoutine != null)
                StopCoroutine(openRoutine);

            openRoutine = StartCoroutine(PlayVirtualScreenOpen());
        }
    }

    IEnumerator PlayVirtualScreenOpen()
    {
        float duration = Mathf.Max(0.05f, openDuration);
        float elapsed = 0f;

        if (enableTextReveal)
        {
            if (planetNameText != null) planetNameText.maxVisibleCharacters = 0;
            if (ownerStatusText != null) ownerStatusText.maxVisibleCharacters = 0;
            if (planetEffectsText != null) planetEffectsText.maxVisibleCharacters = 0;
        }

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            float multX;
            float multY;

            if (t < 0.35f)
            {
                float p = t / 0.35f;
                multX = Mathf.Lerp(0.15f, 1.03f, p);
                multY = 0.04f;
            }
            else
            {
                float p = (t - 0.35f) / 0.65f;
                float easeOut = 1f - Mathf.Pow(1f - p, 3f);
                multX = Mathf.Lerp(1.03f, 1f, easeOut);
                multY = Mathf.Lerp(0.04f, 1f, easeOut);
            }

            if (panelRect != null)
            {
                panelRect.localScale = new Vector3(
                    baseScale.x * multX,
                    baseScale.y * multY,
                    baseScale.z
                );
            }

            if (canvasGroup != null)
            {
                if (enableFlicker && t < 0.45f)
                {
                    float flicker = Mathf.Sin(t * 75f) > 0f ? 0.95f : 0.35f;
                    canvasGroup.alpha = flicker;
                }
                else
                {
                    canvasGroup.alpha = Mathf.Lerp(0.75f, 1f, t);
                }
            }

            if (enableTextReveal)
            {
                RevealCharacters(planetNameText, t);
                RevealCharacters(ownerStatusText, t);
                RevealCharacters(planetEffectsText, t);
            }

            yield return null;
        }

        if (panelRect != null)
            panelRect.localScale = baseScale;

        if (canvasGroup != null)
            canvasGroup.alpha = 1f;

        if (enableTextReveal)
        {
            ResetVisibleCharacters(planetNameText);
            ResetVisibleCharacters(ownerStatusText);
            ResetVisibleCharacters(planetEffectsText);
        }

        openRoutine = null;
    }

    void RevealCharacters(TextMeshProUGUI tmp, float normalizedTime)
    {
        if (tmp == null)
            return;

        tmp.ForceMeshUpdate();
        int total = tmp.textInfo.characterCount;
        tmp.maxVisibleCharacters = Mathf.Clamp(Mathf.CeilToInt(total * normalizedTime), 0, total);
    }

    void ResetVisibleCharacters(TextMeshProUGUI tmp)
    {
        if (tmp != null)
            tmp.maxVisibleCharacters = int.MaxValue;
    }

    void HideTooltip()
    {
        if (openRoutine != null)
        {
            StopCoroutine(openRoutine);
            openRoutine = null;
        }

        if (panelRect != null)
            panelRect.localScale = baseScale;

        currentPlanet = null;

        if (tooltipPanel != null && tooltipPanel.activeSelf)
            tooltipPanel.SetActive(false);
    }

    void UpdatePosition()
    {
        if (panelRect == null || parentCanvas == null)
            return;

        float canvasScale = parentCanvas.scaleFactor > 0f ? parentCanvas.scaleFactor : 1f;

        float screenWidth = panelRect.rect.width * baseScale.x * canvasScale;
        float screenHeight = panelRect.rect.height * baseScale.y * canvasScale;

        float marginX = Mathf.Abs(cursorOffset.x) * canvasScale;
        float marginY = Mathf.Abs(cursorOffset.y) * canvasScale;

        Vector2 mousePos = Input.mousePosition;

        bool flipX = (mousePos.x + marginX + screenWidth) > Screen.width;
        bool flipY = (mousePos.y - marginY - screenHeight) < 0f;

        float offsetX = flipX ? -(screenWidth + marginX) : marginX;
        float offsetY = flipY ? (screenHeight + marginY) : -marginY;

        Vector2 screenPos = mousePos + new Vector2(offsetX, offsetY);

        if (parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
        {
            panelRect.position = screenPos;
        }
        else
        {
            RectTransform canvasRect = parentCanvas.GetComponent<RectTransform>();
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect,
                screenPos,
                parentCanvas.worldCamera,
                out Vector2 localPoint))
            {
                panelRect.localPosition = localPoint;
            }
        }
    }
}