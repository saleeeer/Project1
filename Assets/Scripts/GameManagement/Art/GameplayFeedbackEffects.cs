using UnityEngine;
using System.Collections;

public class GameplayFeedbackEffects : MonoBehaviour
{
    static GameplayFeedbackEffects instance;
    static Material lineMat;
    static Sprite solidLineSprite;

    static GameplayFeedbackEffects EnsureInstance()
    {
        if (instance == null)
        {
            GameObject go = new GameObject("GameplayFeedbackEffects");
            instance = go.AddComponent<GameplayFeedbackEffects>();
        }
        return instance;
    }

    static Sprite GetSolidLineSprite()
    {
        if (solidLineSprite == null)
        {
            Texture2D tex = Texture2D.whiteTexture;
            solidLineSprite = Sprite.Create(
                tex,
                new Rect(0, 0, tex.width, tex.height),
                new Vector2(0f, 0.5f),
                tex.width
            );
        }
        return solidLineSprite;
    }

    static Material GetLineMaterial()
    {
        if (lineMat == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            lineMat = new Material(shader);
            lineMat.mainTexture = Texture2D.whiteTexture;
        }
        return lineMat;
    }

    // ================= 1. LINEA RECTA SOLIDA DE ENVIO DE FLOTA =================

    public static void SpawnFleetOrderLine(Vector3 origin, Vector3 target, Color color)
    {
        EnsureInstance().StartCoroutine(FleetOrderLineRoutine(origin, target, color));
    }

    static IEnumerator FleetOrderLineRoutine(Vector3 origin, Vector3 target, Color color)
    {
        Vector3 delta = target - origin;
        float totalDist = delta.magnitude;
        if (totalDist < 0.5f)
            yield break;

        Vector3 dir = delta / totalDist;
        float edgeOffset = Mathf.Min(1.15f, totalDist * 0.25f);
        Vector3 startEdge = origin + dir * edgeOffset;
        Vector3 endEdge = target - dir * edgeOffset;

        float lineLength = Vector3.Distance(startEdge, endEdge);
        if (lineLength <= 0.05f)
            yield break;

        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        GameObject lineObj = new GameObject("FleetOrderLine");
        lineObj.transform.position = startEdge;
        lineObj.transform.rotation = Quaternion.Euler(0f, 0f, angle);

        SpriteRenderer sr = lineObj.AddComponent<SpriteRenderer>();
        sr.sprite = GetSolidLineSprite();
        sr.sortingOrder = 5;

        float duration = 0.45f;
        float elapsed = 0f;
        float thickness = 0.055f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float ease = 1f - Mathf.Pow(1f - t, 2f);

            lineObj.transform.localScale = new Vector3(lineLength * ease, thickness, 1f);

            float alpha = Mathf.Sin(t * Mathf.PI) * 0.85f;
            sr.color = new Color(color.r, color.g, color.b, alpha);

            yield return null;
        }

        Destroy(lineObj);
    }

    // ================= 2. ONDA EXPANSIVA DE CONQUISTA + REBOTE =================

    public static void SpawnPlanetConquestWave(PlanetData planet, Color empireColor)
    {
        if (planet == null)
            return;

        EnsureInstance().StartCoroutine(ConquestWaveRoutine(planet.transform, empireColor));
    }

    static IEnumerator ConquestWaveRoutine(Transform planetTransform, Color empireColor)
    {
        if (planetTransform == null)
            yield break;

        Vector3 center = planetTransform.position;
        Vector3 originalScale = planetTransform.localScale;

        GameObject ringObj = new GameObject("ConquestShockwave");
        LineRenderer lr = ringObj.AddComponent<LineRenderer>();
        lr.material = GetLineMaterial();
        lr.textureMode = LineTextureMode.Stretch;
        lr.loop = true;
        lr.useWorldSpace = true;
        lr.sortingOrder = 12;

        int segments = 48;
        lr.positionCount = segments;

        float duration = 0.55f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float ease = 1f - Mathf.Pow(1f - t, 3f);

            if (planetTransform != null)
            {
                float bounce = 1f + Mathf.Sin(t * Mathf.PI) * 0.14f;
                planetTransform.localScale = originalScale * bounce;
            }

            float radius = Mathf.Lerp(0.95f, 3.2f, ease);
            float alpha = 1f - t;
            Color c = Color.Lerp(Color.white, empireColor, t * 0.7f);
            c.a = alpha * 0.85f;

            lr.startColor = c;
            lr.endColor = c;
            float width = Mathf.Lerp(0.1f, 0.02f, t);
            lr.startWidth = width;
            lr.endWidth = width;

            for (int i = 0; i < segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2f;
                Vector3 pos = center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
                lr.SetPosition(i, pos);
            }

            yield return null;
        }

        if (planetTransform != null)
            planetTransform.localScale = originalScale;

        Destroy(ringObj);
    }

    // ================= 3. EXPLOSION RAPIDA AL DESTRUIR NAVE =================

    public static void SpawnExplosionBurst(Vector3 position, Color color)
    {
        EnsureInstance().StartCoroutine(ExplosionBurstRoutine(position, color));
    }

    static IEnumerator ExplosionBurstRoutine(Vector3 center, Color color)
    {
        GameObject burstObj = new GameObject("ShipExplosionBurst");
        LineRenderer lr = burstObj.AddComponent<LineRenderer>();
        lr.material = GetLineMaterial();
        lr.textureMode = LineTextureMode.Stretch;
        lr.loop = true;
        lr.useWorldSpace = true;
        lr.sortingOrder = 14;

        int segments = 32;
        lr.positionCount = segments;

        float duration = 0.28f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            float radius = Mathf.Lerp(0.15f, 1.2f, t);
            float alpha = 1f - t;
            Color c = Color.Lerp(Color.white, color, t);
            c.a = alpha;

            lr.startColor = c;
            lr.endColor = c;
            lr.startWidth = Mathf.Lerp(0.1f, 0.02f, t);
            lr.endWidth = lr.startWidth;

            for (int i = 0; i < segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2f;
                Vector3 pos = center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
                lr.SetPosition(i, pos);
            }

            yield return null;
        }

        Destroy(burstObj);
    }
}