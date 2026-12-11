using UnityEngine;
using System.Collections;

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

    GameObject persistentInstance;
    Vector3 basePersistentScale = Vector3.one;
    float currentScaleMultiplier = 1f;
    float deployProgress = 1f;
    float reactivePulse = 0f;
    bool persistentActive = false;

    Color originalSpriteColor;
    Coroutine flashCoroutine;

    void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (spriteRenderer != null)
            originalSpriteColor = spriteRenderer.color;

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

    void Update()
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
        originalSpriteColor = color;
        if (flashCoroutine == null && spriteRenderer != null)
            spriteRenderer.color = color;
    }

    Vector3 GetAnchorPosition()
    {
        if (effectAnchor != null)
            return effectAnchor.position;

        return transform.position;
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

        GameObject effect = Instantiate(
            oneShotPrefab,
            GetAnchorPosition(),
            Quaternion.identity
        );

        Destroy(effect, 3f);
    }

    public void PlayOneShot(GameObject prefab, Vector3 position)
    {
        if (prefab == null)
            return;

        GameObject effect = Instantiate(
            prefab,
            position,
            Quaternion.identity
        );

        Destroy(effect, 3f);
    }

    public void SetSpriteFeedback(bool active, Color color, float alpha)
    {
        if (spriteRenderer == null)
            return;

        if (active)
        {
            spriteRenderer.color = new Color(
                color.r,
                color.g,
                color.b,
                Mathf.Clamp01(alpha)
            );
        }
        else
        {
            StopSpriteFlash();
            RestoreSpriteColor();
        }
    }

    public void PlaySpriteFlash(Color color, float alpha, float duration)
    {
        if (spriteRenderer == null)
            return;

        StopSpriteFlash();

        flashCoroutine = StartCoroutine(
            SpriteFlashRoutine(color, alpha, duration)
        );
    }

    IEnumerator SpriteFlashRoutine(Color color, float alpha, float duration)
    {
        spriteRenderer.color = new Color(
            color.r,
            color.g,
            color.b,
            Mathf.Clamp01(alpha)
        );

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
        if (spriteRenderer != null)
            spriteRenderer.color = originalSpriteColor;
    }
}