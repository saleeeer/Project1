using UnityEngine;
using TMPro;
using System.Collections;

public class SpecialPlanetTooltipUI : MonoBehaviour
{
    public static SpecialPlanetTooltipUI Instance;

    [System.Serializable]
    public class StatRowUI
    {
        public GameObject rowObject;
        public TextMeshProUGUI valueText;
    }

    [Header("Panel UI")]
    public GameObject tooltipPanel;
    public TextMeshProUGUI planetNameText;
    public TextMeshProUGUI ownerStatusText;
    public StatRowUI creditsRow;
    [Tooltip("Opcional: solo se usa si no asignas Credits Row.")]
    public TextMeshProUGUI creditsText;
    public TextMeshProUGUI footerText;

    [Header("Stat Rows (Ya armadas en el Editor)")]
    public StatRowUI powerRow;
    public StatRowUI defenseRow;
    public StatRowUI accuracyRow;
    public StatRowUI intelligenceRow;
    public StatRowUI moraleRow;

    [Header("Vertical Spacing")]
    public float leftPadding = 24f;
    public float topPadding = 24f;
    public float titleSpacing = 45f;
    public float statusSpacing = 38f;
    public float creditsSpacing = 45f;
    public float rowHeight = 46f;
    public float footerTopSpacing = 14f;
    public float bottomPadding = 28f;

    [Header("Credits Row Offset")]
    [Tooltip("Posicion X del texto de creditos respecto al inicio de CreditsRow (ajustalo para que coincida con el texto de Power/Defense).")]
    public float creditsValueOffsetX = 48f;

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
    EmpireStatType? hoveredStat = null;
    EmpireStatType? currentStat = null;
    Coroutine openRoutine;

    bool IsEnglish()
    {
        return LocalizationManager.Instance != null && LocalizationManager.Instance.IsEnglish();
    }

    string TranslateIfKey(string raw)
    {
        if (string.IsNullOrEmpty(raw) || LocalizationManager.Instance == null)
            return raw;

        return LocalizationManager.Instance.GetText(raw, raw, raw);
    }

    void Awake()
    {
        Instance = this;

        NormalizeRowChildren(creditsRow);
        NormalizeRowChildren(powerRow);
        NormalizeRowChildren(defenseRow);
        NormalizeRowChildren(accuracyRow);
        NormalizeRowChildren(intelligenceRow);
        NormalizeRowChildren(moraleRow);

        if (creditsRow != null && creditsRow.valueText != null && creditsValueOffsetX > 0f)
        {
            RectTransform valRect = creditsRow.valueText.rectTransform;
            valRect.anchoredPosition = new Vector2(creditsValueOffsetX, valRect.anchoredPosition.y);
        }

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

    void NormalizeRowChildren(StatRowUI row)
    {
        if (row == null || row.rowObject == null)
            return;

        RectTransform rowRect = row.rowObject.GetComponent<RectTransform>();
        if (rowRect == null)
            return;

        for (int i = 0; i < rowRect.childCount; i++)
        {
            RectTransform child = rowRect.GetChild(i) as RectTransform;
            if (child == null)
                continue;

            child.anchorMin = new Vector2(0f, 1f);
            child.anchorMax = new Vector2(0f, 1f);
            child.pivot = new Vector2(0f, 1f);
            child.anchoredPosition = new Vector2(child.anchoredPosition.x, 0f);
        }
    }

    public void SetHoveredStat(EmpireStatType statType)
    {
        hoveredStat = statType;
    }

    public void ClearHoveredStat(EmpireStatType statType)
    {
        if (hoveredStat == statType)
            hoveredStat = null;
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

        // Prioridad 1: Icono de estadistica en la interfaz
        if (hoveredStat.HasValue)
        {
            if (followCursor)
                UpdatePosition();

            ShowStatTooltip(hoveredStat.Value);
            return;
        }

        // Prioridad 2: Planeta especial en el mapa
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

    void ShowStatTooltip(EmpireStatType statType)
    {
        bool isNewTarget = currentStat != statType || currentPlanet != null || !tooltipPanel.activeSelf;
        currentStat = statType;
        currentPlanet = null;

        if (!tooltipPanel.activeSelf)
            tooltipPanel.SetActive(true);

        bool isEn = IsEnglish();
        EmpireStats stats = GameManager.Instance.GetEmpireTotalStats(GameManager.Instance.playerEmpireIndex);

        string title = "";
        string valueHeader = "";
        string description = "";
        Color statusColor = new Color(0.55f, 0.85f, 1f);

        switch (statType)
        {
            case EmpireStatType.Power:
                float dmgMult = Mathf.Clamp(0.5f + (stats.power * 0.25f), 0.4f, 5f);
                title = isEn ? "POWER" : "PODER";
                valueHeader = $"{stats.power:0.0} (x{dmgMult:0.00} DMG)";
                description = isEn
                    ? "Increases ship base damage."
                    : "Sube el dano base de tus naves.";
                statusColor = new Color(1f, 0.55f, 0.45f);
                break;

            case EmpireStatType.Defense:
                float hpMult = Mathf.Clamp(0.5f + (stats.defense * 0.25f), 0.5f, 5f);
                title = isEn ? "DEFENSE" : "AGUANTE";
                valueHeader = $"{stats.defense:0.0} (x{hpMult:0.00} HP)";
                description = isEn
                    ? "Increases ship max health."
                    : "Sube la vida maxima de tus naves.";
                statusColor = new Color(0.45f, 0.85f, 1f);
                break;

            case EmpireStatType.Accuracy:
                int critChance = Mathf.RoundToInt(stats.GetCritChance() * 100f);
                float critDmg = stats.GetCritDamageMultiplier();
                title = isEn ? "ACCURACY" : "PRECISION";
                valueHeader = $"{stats.accuracy:0.0} ({critChance}% · x{critDmg:0.0})";
                description = isEn
                    ? "Boosts crit chance & crit damage."
                    : "Sube probabilidad y dano critico.";
                statusColor = new Color(0.95f, 0.9f, 0.4f);
                break;

            case EmpireStatType.Morale:
                float moraleMult = stats.GetMoralePenaltyMultiplier();
                int penaltyPct = Mathf.RoundToInt((1f - moraleMult) * 100f);
                title = isEn ? "MORALE" : "AUTOESTIMA";
                valueHeader = penaltyPct > 0
                    ? $"{stats.morale:0.0} (-{penaltyPct}% STATS)"
                    : $"{stats.morale:0.0} (OK)";
                description = isEn
                    ? "Low morale penalizes all other stats."
                    : "Si baja, penaliza las demas stats.";
                statusColor = penaltyPct > 0
                    ? new Color(1f, 0.42f, 0.42f)
                    : new Color(0.45f, 1f, 0.65f);
                break;

            case EmpireStatType.Intelligence:
                float incMult = stats.GetIncomeMultiplier();
                title = isEn ? "INTELLIGENCE" : "INTELIGENCIA";
                valueHeader = $"{stats.intelligence:0.0} (x{incMult:0.00} CR)";
                description = isEn
                    ? "Multiplies income & helps in events."
                    : "Multiplica creditos y ayuda en eventos.";
                statusColor = new Color(0.55f, 0.95f, 0.85f);
                break;
        }

        float currentY = -Mathf.Abs(topPadding);

        if (planetNameText != null)
        {
            planetNameText.text = StripAccents(title);
            SetTopLeftPosition(planetNameText.rectTransform, leftPadding, currentY);
            currentY -= titleSpacing;
        }

        if (ownerStatusText != null)
        {
            ownerStatusText.text = StripAccents(valueHeader);
            ownerStatusText.color = statusColor;
            SetTopLeftPosition(ownerStatusText.rectTransform, leftPadding, currentY);
            currentY -= statusSpacing;
        }

        // Ocultar filas de planetas
        if (creditsRow != null && creditsRow.rowObject != null) creditsRow.rowObject.SetActive(false);
        if (creditsText != null) creditsText.gameObject.SetActive(false);
        if (powerRow != null && powerRow.rowObject != null) powerRow.rowObject.SetActive(false);
        if (defenseRow != null && defenseRow.rowObject != null) defenseRow.rowObject.SetActive(false);
        if (accuracyRow != null && accuracyRow.rowObject != null) accuracyRow.rowObject.SetActive(false);
        if (intelligenceRow != null && intelligenceRow.rowObject != null) intelligenceRow.rowObject.SetActive(false);
        if (moraleRow != null && moraleRow.rowObject != null) moraleRow.rowObject.SetActive(false);

        if (footerText != null)
        {
            footerText.gameObject.SetActive(true);
            footerText.enableWordWrapping = true;

            if (panelRect != null)
            {
                float maxTextWidth = Mathf.Max(80f, panelRect.rect.width - (leftPadding * 2f));
                footerText.rectTransform.sizeDelta = new Vector2(maxTextWidth, footerText.rectTransform.sizeDelta.y);
            }

            footerText.text = StripAccents(description);
            SetTopLeftPosition(footerText.rectTransform, leftPadding, currentY - footerTopSpacing);
            footerText.ForceMeshUpdate();
            float textHeight = Mathf.Max(rowHeight, footerText.preferredHeight);
            currentY -= (textHeight + footerTopSpacing);
        }

        if (panelRect != null)
        {
            float totalHeight = Mathf.Abs(currentY) + bottomPadding;
            panelRect.sizeDelta = new Vector2(panelRect.sizeDelta.x, totalHeight);
        }

        if (isNewTarget)
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(AudioManager.Instance.tooltipOpen, true);

            if (openRoutine != null)
                StopCoroutine(openRoutine);

            openRoutine = StartCoroutine(PlayVirtualScreenOpen());
        }
    }

    void ShowTooltip(PlanetData planet)
    {
        bool isNewTarget = currentPlanet != planet || currentStat != null || !tooltipPanel.activeSelf;
        currentPlanet = planet;
        currentStat = null;

        if (!tooltipPanel.activeSelf)
            tooltipPanel.SetActive(true);

        int playerIndex = GameManager.Instance.playerEmpireIndex;
        bool isOwnedByPlayer = planet.ownerEmpireIndex == playerIndex;
        bool isEn = IsEnglish();

        float currentY = -Mathf.Abs(topPadding);

        if (planetNameText != null)
        {
            string displayName = TranslateIfKey(planet.GetDisplayName());
            planetNameText.text = StripAccents(displayName);
            SetTopLeftPosition(planetNameText.rectTransform, leftPadding, currentY);
            currentY -= titleSpacing;
        }

        if (ownerStatusText != null)
        {
            if (isOwnedByPlayer)
            {
                ownerStatusText.text = isEn ? "UNDER YOUR CONTROL" : "BAJO TU CONTROL";
                ownerStatusText.color = new Color(0.4f, 1f, 0.5f);
            }
            else if (planet.ownerEmpireIndex == -1)
            {
                ownerStatusText.text = isEn ? "UNCONQUERED" : "SIN CONQUISTAR";
                ownerStatusText.color = new Color(0.8f, 0.8f, 0.8f);
            }
            else
            {
                ownerStatusText.text = isEn ? "CONTROLLED BY RIVAL" : "CONTROLADO POR RIVAL";
                ownerStatusText.color = new Color(1f, 0.45f, 0.45f);
            }

            SetTopLeftPosition(ownerStatusText.rectTransform, leftPadding, currentY);
            currentY -= statusSpacing;
        }

        PlanetData.PlanetTooltipData data = planet.GetTooltipData(isOwnedByPlayer);
        string cleanCredits = CleanCreditsText(data.creditsText);

        if (creditsRow != null && creditsRow.rowObject != null)
        {
            bool hasCredits = !string.IsNullOrEmpty(cleanCredits);
            creditsRow.rowObject.SetActive(hasCredits);

            if (hasCredits)
            {
                RectTransform rowRect = creditsRow.rowObject.GetComponent<RectTransform>();
                SetTopLeftPosition(rowRect, leftPadding, currentY);

                if (creditsRow.valueText != null)
                    creditsRow.valueText.text = cleanCredits;

                currentY -= creditsSpacing;
            }
        }
        else if (creditsText != null)
        {
            creditsText.gameObject.SetActive(true);
            creditsText.text = cleanCredits;
            SetTopLeftPosition(creditsText.rectTransform, leftPadding, currentY);
            currentY -= creditsSpacing;
        }

        currentY = PlaceStatRow(powerRow, data.power, currentY);
        currentY = PlaceStatRow(defenseRow, data.defense, currentY);
        currentY = PlaceStatRow(accuracyRow, data.accuracy, currentY);
        currentY = PlaceStatRow(intelligenceRow, data.intelligence, currentY);
        currentY = PlaceStatRow(moraleRow, data.morale, currentY);

        if (footerText != null)
        {
            string cleanFooter = StripAccents(TranslateIfKey(data.footerText));
            bool hasFooter = !string.IsNullOrEmpty(cleanFooter);
            footerText.gameObject.SetActive(hasFooter);

            if (hasFooter)
            {
                SetTopLeftPosition(footerText.rectTransform, leftPadding, currentY - footerTopSpacing);
                footerText.text = cleanFooter;
                currentY -= (rowHeight + footerTopSpacing);
            }
        }

        if (panelRect != null)
        {
            float totalHeight = Mathf.Abs(currentY) + bottomPadding;
            panelRect.sizeDelta = new Vector2(panelRect.sizeDelta.x, totalHeight);
        }

        if (isNewTarget)
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(AudioManager.Instance.tooltipOpen, true);

            if (openRoutine != null)
                StopCoroutine(openRoutine);

            openRoutine = StartCoroutine(PlayVirtualScreenOpen());
        }
    }

    string CleanCreditsText(string raw)
    {
        if (string.IsNullOrEmpty(raw))
            return string.Empty;

        string text = StripAccents(raw);

        int colonIndex = text.IndexOf(':');
        if (colonIndex >= 0 && colonIndex + 1 < text.Length)
            text = text.Substring(colonIndex + 1);

        // Quitar la palabra CREDITOS/CREDITO/CREDITS/CREDIT (mayusculas o minusculas)
        text = System.Text.RegularExpressions.Regex.Replace(
            text,
            @"\b(creditos?|credits?)\b",
            "",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase
        ).Trim();

        if (string.IsNullOrEmpty(text))
            return string.Empty;

        // Formatear igual que las filas de stats ("= +4") si viene solo el numero
        if (!text.StartsWith("="))
        {
            if (!text.StartsWith("+") && !text.StartsWith("-"))
                text = "+" + text;

            text = "= " + text;
        }

        return text;
    }

    string StripAccents(string input)
    {
        if (string.IsNullOrEmpty(input))
            return input;

        return input
            .Replace('á', 'a').Replace('é', 'e').Replace('í', 'i').Replace('ó', 'o').Replace('ú', 'u')
            .Replace('Á', 'A').Replace('É', 'E').Replace('Í', 'I').Replace('Ó', 'O').Replace('Ú', 'U')
            .Replace('ü', 'u').Replace('Ü', 'U');
    }

    void SetTopLeftPosition(RectTransform rect, float x, float y)
    {
        if (rect == null)
            return;

        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, y);
    }

    float PlaceStatRow(StatRowUI row, PlanetData.StatTooltipEntry entry, float currentY)
    {
        if (row == null || row.rowObject == null)
            return currentY;

        row.rowObject.SetActive(entry.active);

        if (!entry.active)
            return currentY;

        RectTransform rowRect = row.rowObject.GetComponent<RectTransform>();
        SetTopLeftPosition(rowRect, leftPadding, currentY);

        if (row.valueText != null)
        {
            row.valueText.text = StripAccents(entry.formattedValue);
            row.valueText.color = entry.valueColor;
        }

        return currentY - rowHeight;
    }

    IEnumerator PlayVirtualScreenOpen()
    {
        float duration = Mathf.Max(0.05f, openDuration);
        float elapsed = 0f;

        if (enableTextReveal)
            SetAllTextsMaxVisible(0);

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
                RevealAllTexts(t);

            yield return null;
        }

        if (panelRect != null)
            panelRect.localScale = baseScale;

        if (canvasGroup != null)
            canvasGroup.alpha = 1f;

        if (enableTextReveal)
            SetAllTextsMaxVisible(int.MaxValue);

        openRoutine = null;
    }

    void SetAllTextsMaxVisible(int count)
    {
        if (planetNameText != null) planetNameText.maxVisibleCharacters = count;
        if (ownerStatusText != null) ownerStatusText.maxVisibleCharacters = count;
        if (creditsText != null) creditsText.maxVisibleCharacters = count;
        if (footerText != null) footerText.maxVisibleCharacters = count;

        SetRowTextMaxVisible(creditsRow, count);
        SetRowTextMaxVisible(powerRow, count);
        SetRowTextMaxVisible(defenseRow, count);
        SetRowTextMaxVisible(accuracyRow, count);
        SetRowTextMaxVisible(intelligenceRow, count);
        SetRowTextMaxVisible(moraleRow, count);
    }

    void SetRowTextMaxVisible(StatRowUI row, int count)
    {
        if (row != null && row.valueText != null)
            row.valueText.maxVisibleCharacters = count;
    }

    void RevealAllTexts(float normalizedTime)
    {
        RevealCharacters(planetNameText, normalizedTime);
        RevealCharacters(ownerStatusText, normalizedTime);
        RevealCharacters(creditsText, normalizedTime);
        RevealCharacters(footerText, normalizedTime);

        if (creditsRow != null) RevealCharacters(creditsRow.valueText, normalizedTime);
        if (powerRow != null) RevealCharacters(powerRow.valueText, normalizedTime);
        if (defenseRow != null) RevealCharacters(defenseRow.valueText, normalizedTime);
        if (accuracyRow != null) RevealCharacters(accuracyRow.valueText, normalizedTime);
        if (intelligenceRow != null) RevealCharacters(intelligenceRow.valueText, normalizedTime);
        if (moraleRow != null) RevealCharacters(moraleRow.valueText, normalizedTime);
    }

    void RevealCharacters(TextMeshProUGUI tmp, float normalizedTime)
    {
        if (tmp == null || !tmp.gameObject.activeInHierarchy)
            return;

        tmp.ForceMeshUpdate();
        int total = tmp.textInfo.characterCount;
        tmp.maxVisibleCharacters = Mathf.Clamp(Mathf.CeilToInt(total * normalizedTime), 0, total);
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
        currentStat = null;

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