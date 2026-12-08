using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class BomberMissileBarrage : ShipAbility
{
    [Header("Rapid Fire")]
    [Range(0f, 1f)]
    public float activationChance = 0.25f;

    public float attackRateMultiplier = 1.5f;
    public float duration = 2f;

    [Header("Visual Feedback")]
    public Color abilityActiveColor = new Color(1f, 0.45f, 0.15f, 1f);

    private bool rapidFireActive = false;
    private Coroutine rapidFireCoroutine;
    private AbilityFeedback feedback;

    private readonly List<SpriteRenderer> shipRenderers = new List<SpriteRenderer>();
    private readonly List<Color> originalColors = new List<Color>();

    void Awake()
    {
        feedback = GetComponent<AbilityFeedback>();
        CacheShipRenderers();
    }

    void CacheShipRenderers()
    {
        shipRenderers.Clear();
        originalColors.Clear();

        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null || renderers[i].gameObject.name == "LegibilityGlow")
                continue;

            shipRenderers.Add(renderers[i]);
            originalColors.Add(renderers[i].color);
        }
    }

    void SetAbilityColor(bool active)
    {
        for (int i = 0; i < shipRenderers.Count; i++)
        {
            if (shipRenderers[i] == null)
                continue;

            shipRenderers[i].color = active ? abilityActiveColor : originalColors[i];
        }
    }

    void OnDisable()
    {
        if (rapidFireActive)
        {
            rapidFireActive = false;
            SetAbilityColor(false);
        }
    }

    public override float GetAttackRateMultiplier()
    {
        return rapidFireActive ? attackRateMultiplier : 1f;
    }

    public override void OnBulletHit(ShipCombat target, float damage)
    {
        // No uso el impacto para activar la habilidad.
        // La activación se decide al iniciar cada ataque.
    }

    public bool TryActivateRapidFire()
    {
        if (rapidFireActive || Random.value > activationChance)
            return false;

        if (rapidFireCoroutine != null)
            StopCoroutine(rapidFireCoroutine);

        rapidFireCoroutine = StartCoroutine(RapidFireRoutine());
        return true;
    }

    private IEnumerator RapidFireRoutine()
    {
        rapidFireActive = true;
        SetAbilityColor(true);

        if (feedback != null)
            feedback.PlayOneShot();

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(
                AudioManager.Instance.rapidFireSound
            );
        }

        yield return new WaitForSeconds(duration);

        SetAbilityColor(false);
        rapidFireActive = false;
        rapidFireCoroutine = null;
    }
}