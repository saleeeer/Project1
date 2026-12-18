using UnityEngine;

public class ShipAbility : MonoBehaviour
{
    protected AbilityFeedback feedback;

    protected virtual void Awake()
    {
        feedback = GetComponent<AbilityFeedback>();
        if (feedback == null)
            feedback = gameObject.AddComponent<AbilityFeedback>();
    }

    protected void PlayAbilitySound(AudioClip clip, bool randomPitch = false, float pitch = 1f)
    {
        if (clip != null && AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(clip, randomPitch, pitch);
    }

    public virtual float GetSpeedMultiplier() => 1f;
    public virtual float GetAttackRateMultiplier() => 1f;
    public virtual float GetDamageMultiplier() => 1f;
    public virtual bool TryEvadeDamage(float damage) => false;
    public virtual bool TrySpecialAttack(ShipCombat target, float damage) => false;
    public virtual void OnBulletHit(ShipCombat target, float damage) { }
    public virtual float GetAllyDamageMultiplier(Vector3 allyPosition) => 1f;
    public virtual float GetAllyAttackRateMultiplier(Vector3 allyPosition) => 1f;
    public virtual float GetIncomingDamageMultiplier(Vector3 allyPosition) => 1f;
    public virtual void OnAttackFired() { }
    public virtual bool CanBypassStarlanes() => false;
    public virtual bool CanCapturePlanets() => true;
    public virtual void OnEnemyKilled(ShipMovement victim) { }
}