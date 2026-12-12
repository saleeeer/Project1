using UnityEngine;

public class BomberEMP : ShipAbility
{
    [Header("EMP")]
    public float duration = 3f;

    [Range(0.1f, 1f)]
    public float speedMultiplier = 0.5f;

    [Range(0.1f, 1f)]
    public float attackRateMultiplier = 0.5f;

    public GameObject empImpactPrefab;

    [Header("Exaggerated EMP Hit Feedback")]
    public Color empElectricColor = new Color(0.25f, 0.92f, 1f, 1f);
    public Color empArcFlashColor = new Color(0.85f, 0.98f, 1f, 1f);
    [Tooltip("Intensidad de la sacudida inicial al recibir el EMP.")]
    public float initialShakeIntensity = 0.34f;
    [Tooltip("Duracion de la sacudida violenta inicial.")]
    public float initialShakeDuration = 0.45f;
    [Tooltip("Espasmos de rotacion (grados) por cortocircuito.")]
    public float rotationJitterAngle = 16f;
    [Tooltip("Dibuja arcos electricos saltando alrededor de la nave afectada.")]
    public bool spawnElectricArcs = true;

    public override void OnBulletHit(ShipCombat target, float damage)
    {
        if (target == null)
            return;

        if (empImpactPrefab != null)
        {
            GameObject effect = Instantiate(
                empImpactPrefab,
                target.transform.position,
                Quaternion.identity
            );

            effect.transform.SetParent(target.transform, true);
            Destroy(effect, duration);
        }

        target.ApplyEMP(duration, speedMultiplier, attackRateMultiplier);
        TriggerEMPTargetFeedback(target);

        if (AudioManager.Instance != null)
            PlayAbilitySound(AudioManager.Instance.empSound, true, 1.05f);
    }

    void TriggerEMPTargetFeedback(ShipCombat target)
    {
        EMPDisruptionVisual visual = target.GetComponent<EMPDisruptionVisual>();
        if (visual == null)
            visual = target.gameObject.AddComponent<EMPDisruptionVisual>();

        visual.TriggerEMP(
            duration,
            empElectricColor,
            empArcFlashColor,
            initialShakeIntensity,
            initialShakeDuration,
            rotationJitterAngle,
            spawnElectricArcs
        );
    }
}