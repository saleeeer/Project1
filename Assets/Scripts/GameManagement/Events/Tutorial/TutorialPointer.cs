using UnityEngine;
using UnityEngine.UI;

public class TutorialPointer : MonoBehaviour
{
    public static TutorialPointer Instance;

    [Header("References")]
    [Tooltip("Canvas principal donde se dibuja la UI del tutorial.")]
    public Canvas parentCanvas;
    [Tooltip("Opcional: sprite de anillo/circulo. Si queda vacio se crea un circulo/borde basico.")]
    public Sprite ringSprite;
    [Tooltip("Opcional: sprite de flecha apuntando hacia abajo.")]
    public Sprite arrowSprite;

    [Header("Visual Style")]
    public Color pointerColor = new Color(0.22f, 0.74f, 0.97f, 1f); // Celeste holograma
    public float ringBaseSize = 110f;
    public float pulseSpeed = 4.5f;
    public float pulseScaleAmount = 0.16f;
    public float arrowSize = 42f;
    public float arrowBounceAmount = 14f;
    public Vector2 arrowOffset = new Vector2(0f, 68f);

    RectTransform pointerRoot;
    RectTransform ringRect;
    RectTransform arrowRect;
    Image ringImage;
    Image arrowImage;

    Transform worldTarget;
    RectTransform uiTarget;
    Vector2 uiExtraOffset;
    bool isActive = false;

    void Awake()
    {
        Instance = this;

        if (parentCanvas == null)
            parentCanvas = GetComponentInParent<Canvas>();

        BuildPointerUI();
        Hide();
    }

    void BuildPointerUI()
    {
        if (parentCanvas == null)
            return;

        GameObject rootObj = new GameObject("TutorialPointer_Root", typeof(RectTransform));
        rootObj.transform.SetParent(parentCanvas.transform, false);
        pointerRoot = rootObj.GetComponent<RectTransform>();
        pointerRoot.anchorMin = new Vector2(0.5f, 0.5f);
        pointerRoot.anchorMax = new Vector2(0.5f, 0.5f);
        pointerRoot.pivot = new Vector2(0.5f, 0.5f);
        pointerRoot.sizeDelta = Vector2.zero;

        // Anillo pulsante
        GameObject ringObj = new GameObject("Ring", typeof(RectTransform), typeof(Image));
        ringObj.transform.SetParent(pointerRoot, false);
        ringRect = ringObj.GetComponent<RectTransform>();
        ringRect.sizeDelta = new Vector2(ringBaseSize, ringBaseSize);
        ringImage = ringObj.GetComponent<Image>();
        ringImage.raycastTarget = false;
        ringImage.color = pointerColor;
        if (ringSprite != null)
            ringImage.sprite = ringSprite;
        else
            ringImage.color = new Color(pointerColor.r, pointerColor.g, pointerColor.b, 0.28f);

        // Flecha rebotando
        GameObject arrowObj = new GameObject("Arrow", typeof(RectTransform), typeof(Image));
        arrowObj.transform.SetParent(pointerRoot, false);
        arrowRect = arrowObj.GetComponent<RectTransform>();
        arrowRect.sizeDelta = new Vector2(arrowSize, arrowSize);
        arrowImage = arrowObj.GetComponent<Image>();
        arrowImage.raycastTarget = false;
        arrowImage.color = pointerColor;
        if (arrowSprite != null)
            arrowImage.sprite = arrowSprite;
    }

    public void PointAtWorld(Transform target, float customRingSize = -1f)
    {
        worldTarget = target;
        uiTarget = null;
        uiExtraOffset = Vector2.zero;
        isActive = target != null;

        if (ringRect != null)
        {
            float size = customRingSize > 0f ? customRingSize : ringBaseSize;
            ringRect.sizeDelta = new Vector2(size, size);
        }

        if (pointerRoot != null)
        {
            pointerRoot.gameObject.SetActive(isActive);
            pointerRoot.SetAsLastSibling();
        }
    }

    public void PointAtUI(RectTransform target, Vector2 extraOffset = default, float customRingSize = -1f)
    {
        uiTarget = target;
        worldTarget = null;
        uiExtraOffset = extraOffset;
        isActive = target != null;

        if (ringRect != null)
        {
            float size = customRingSize > 0f ? customRingSize : ringBaseSize;
            ringRect.sizeDelta = new Vector2(size, size);
        }

        if (pointerRoot != null)
        {
            pointerRoot.gameObject.SetActive(isActive);
            pointerRoot.SetAsLastSibling();
        }
    }

    public void Hide()
    {
        isActive = false;
        worldTarget = null;
        uiTarget = null;

        if (pointerRoot != null)
            pointerRoot.gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        if (!isActive || pointerRoot == null || parentCanvas == null)
            return;

        Vector2 screenPos;

        if (worldTarget != null)
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                Hide();
                return;
            }
            screenPos = cam.WorldToScreenPoint(worldTarget.position);
        }
        else if (uiTarget != null)
        {
            if (!uiTarget.gameObject.activeInHierarchy)
            {
                pointerRoot.gameObject.SetActive(false);
                return;
            }

            if (!pointerRoot.gameObject.activeSelf)
                pointerRoot.gameObject.SetActive(true);

            Camera uiCam = parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : parentCanvas.worldCamera;
            screenPos = RectTransformUtility.WorldToScreenPoint(uiCam, uiTarget.position) + uiExtraOffset;
        }
        else
        {
            Hide();
            return;
        }

        RectTransform canvasRect = parentCanvas.GetComponent<RectTransform>();
        Camera convCam = parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : parentCanvas.worldCamera;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPos, convCam, out Vector2 localPoint))
        {
            pointerRoot.localPosition = localPoint;
        }

        float t = Time.unscaledTime * pulseSpeed;

        // Pulso del anillo
        if (ringRect != null)
        {
            float scale = 1f + Mathf.Sin(t) * pulseScaleAmount;
            ringRect.localScale = new Vector3(scale, scale, 1f);
        }

        // Rebote de la flecha
        if (arrowRect != null)
        {
            float bounce = Mathf.Abs(Mathf.Sin(t)) * arrowBounceAmount;
            arrowRect.anchoredPosition = arrowOffset + new Vector2(0f, bounce);
        }
    }
}