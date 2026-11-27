using UnityEngine;

public class TitleFloatUI : MonoBehaviour
{
    [Header("Float Settings")]
    [Tooltip("Distancia en pixeles hacia arriba y abajo.")]
    public float amplitude = 12f;

    [Tooltip("Velocidad de oscilacion.")]
    public float frequency = 1.5f;

    [Header("Subtle Tilt (Opcional)")]
    [Tooltip("Pequena inclinacion en grados para darle mas vida (0 para desactivar).")]
    public float rotationAmplitude = 1.2f;

    RectTransform rectTransform;
    Vector2 startAnchoredPos;
    Quaternion startRotation;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        startAnchoredPos = rectTransform.anchoredPosition;
        startRotation = rectTransform.localRotation;
    }

    void Update()
    {
        float time = Time.unscaledTime * frequency;

        // Movimiento vertical suave
        float offsetY = Mathf.Sin(time) * amplitude;
        rectTransform.anchoredPosition = new Vector2(
            startAnchoredPos.x,
            startAnchoredPos.y + offsetY
        );

        // Inclinacion sutil desfasada
        if (rotationAmplitude > 0f)
        {
            float angleZ = Mathf.Cos(time * 0.8f) * rotationAmplitude;
            rectTransform.localRotation = startRotation * Quaternion.Euler(0f, 0f, angleZ);
        }
    }
}