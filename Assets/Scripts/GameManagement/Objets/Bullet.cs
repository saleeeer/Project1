using UnityEngine;

public class Bullet : MonoBehaviour
{
    public float speed = 10f;
    public float damage = 5f;

    Transform target;
    ShipCombat shooter;
    ShipCombat targetCombat;
    ShipAbility[] shooterAbilities;

    public void Init(
        Transform targetTransform,
        float dmg,
        ShipCombat shooterCombat)
    {
        target = targetTransform;
        damage = dmg;
        shooter = shooterCombat;

        if (target != null)
            targetCombat = target.GetComponent<ShipCombat>();

        if (shooter != null)
            shooterAbilities = shooter.GetComponents<ShipAbility>();
    }

    void Update()
    {
        if (target == null)
        {
            Destroy(gameObject);
            return;
        }

        Vector3 toTarget = target.position - transform.position;
        float step = speed * Time.deltaTime;

        // Si el paso de este frame alcanza o supera el objetivo, impacta directamente
        if (toTarget.sqrMagnitude <= Mathf.Max(0.01f, step * step))
        {
            transform.position = target.position;
            OnImpact();
            return;
        }

        transform.position += toTarget.normalized * step;
    }

    void OnImpact()
    {
        if (targetCombat == null && target != null)
            targetCombat = target.GetComponent<ShipCombat>();

        if (targetCombat != null)
        {
            if (shooterAbilities != null)
            {
                for (int i = 0; i < shooterAbilities.Length; i++)
                {
                    if (shooterAbilities[i] != null)
                        shooterAbilities[i].OnBulletHit(targetCombat, damage);
                }
            }

            targetCombat.TakeDamage(damage, shooter);
        }

        Destroy(gameObject);
    }
}