using UnityEngine;
using System.Collections;

public class ShipCombat : MonoBehaviour
{
    [Header("Base Stats")]
    public float baseDamage = 5f;
    public float baseHealth = 20f;
    public float attackRate = 1f;
    public float attackRange = 2f;

    [Header("Bullet")]
    public Bullet bulletPrefab;
    public Transform firePoint;
    public AudioClip customShootSound;

    [Header("Death")]
    public GameObject explosionPrefab;

    float maxHealth;
    float currentHealth;
    float lastAttackTime;

    ShipMovement movement;
    ShipAbility[] abilities;
    AbilityFeedback feedback;
    Coroutine flashRoutine;

    float empEndTime;
    float empSpeedMultiplier = 1f;
    float empAttackRateMultiplier = 1f;

    float cloakEndTime;

    void Awake()
    {
        movement = GetComponent<ShipMovement>();
        abilities = GetComponents<ShipAbility>();
        feedback = GetComponent<AbilityFeedback>();
        if (feedback == null)
            feedback = gameObject.AddComponent<AbilityFeedback>();

        maxHealth = baseHealth;
        currentHealth = maxHealth;
    }

    void Start()
    {
        SyncMaxHealthWithStats(true);
    }

    void Update()
    {
        if (IsCloaked() && feedback != null)
        {
            feedback.SetFrameTint(new Color(0.55f, 0.35f, 0.85f, 1f), 0.45f, 0.35f);
        }
    }

    void SyncMaxHealthWithStats(bool fullHeal)
    {
        if (movement == null || GameManager.Instance == null)
            return;

        EmpireStats stats = GameManager.Instance.GetEmpireTotalStats(movement.empireIndex);
        float healthMultiplier = Mathf.Clamp(0.5f + (stats.defense * 0.25f), 0.5f, 5f);
        float newMaxHealth = baseHealth * healthMultiplier;

        if (fullHeal)
        {
            maxHealth = newMaxHealth;
            currentHealth = maxHealth;
        }
        else if (!Mathf.Approximately(newMaxHealth, maxHealth))
        {
            float ratio = maxHealth > 0f ? currentHealth / maxHealth : 1f;
            maxHealth = newMaxHealth;
            currentHealth = Mathf.Clamp(maxHealth * ratio, 1f, maxHealth);
        }
    }

    // ================= COMBAT =================

    public void TryAttack(ShipCombat target)
    {
        if (target == null)
            return;

        float rate = attackRate;

        if (abilities != null)
        {
            for (int i = 0; i < abilities.Length; i++)
            {
                if (abilities[i] != null)
                    rate *= abilities[i].GetAttackRateMultiplier();
            }
        }

        rate *= GetAllyAttackRateMultiplier();
        rate *= GetExternalAttackRateMultiplier();

        rate = Mathf.Max(0.01f, rate);

        if (Time.time - lastAttackTime < 1f / rate)
            return;

        lastAttackTime = Time.time;

        float damage = CalculateDamage(target);

        if (abilities != null)
        {
            for (int i = 0; i < abilities.Length; i++)
            {
                if (abilities[i] != null && abilities[i].TrySpecialAttack(target, damage))
                    return;
            }
        }

        SpawnBullet(target, damage);

        if (abilities != null)
        {
            for (int i = 0; i < abilities.Length; i++)
            {
                if (abilities[i] != null)
                    abilities[i].OnAttackFired();
            }
        }
    }

    public void SpawnBullet(ShipCombat target, float damage)
    {
        if (bulletPrefab == null || target == null)
            return;

        Transform spawnPoint = firePoint != null ? firePoint : transform;

        Bullet bullet = Instantiate(
            bulletPrefab,
            spawnPoint.position,
            spawnPoint.rotation
        );

        bullet.Init(target.transform, damage, this);

        if (AudioManager.Instance != null)
        {
            AudioClip clipToPlay = customShootSound != null
                ? customShootSound
                : AudioManager.Instance.defaultShoot;

            AudioManager.Instance.PlaySFX(clipToPlay, false, Random.Range(0.92f, 1.08f));
        }
    }

    float CalculateDamage(ShipCombat target)
    {
        if (movement == null || GameManager.Instance == null)
            return baseDamage;

        EmpireStats attackerStats =
            GameManager.Instance.GetEmpireTotalStats(movement.empireIndex);

        float damage = baseDamage;

        // Poder
        damage *= Mathf.Clamp(0.5f + (attackerStats.power * 0.25f), 0.4f, 5f);

        // Autoestima (multiplicador global)
        damage *= attackerStats.GetGlobalMultiplier();

        // Precision (probabilidad y multiplicador de dano critico)
        if (Random.value < attackerStats.GetCritChance())
        {
            damage *= attackerStats.GetCritDamageMultiplier();
        }

        if (abilities != null)
        {
            for (int i = 0; i < abilities.Length; i++)
            {
                if (abilities[i] != null)
                    damage *= abilities[i].GetDamageMultiplier();
            }
        }

        damage *= GetAllyDamageMultiplier();

        return damage;
    }

    // ================= DAMAGE =================

    public void TakeDamage(float amount, ShipCombat attacker = null)
    {
        SyncMaxHealthWithStats(false);

        if (abilities != null)
        {
            for (int i = 0; i < abilities.Length; i++)
            {
                if (abilities[i] != null && abilities[i].TryEvadeDamage(amount))
                {
                    TriggerFlash(new Color(0.35f, 0.95f, 1f, 0.7f), 1.08f);
                    return;
                }
            }
        }

        amount *= GetIncomingDamageMultiplier();

        currentHealth -= amount;
        TriggerFlash(new Color(1f, 0.35f, 0.35f, 1f), 0.88f);

        if (currentHealth <= 0f)
            Die(attacker);
    }

    void TriggerFlash(Color flashColor, float scalePunch)
    {
        if (!gameObject.activeInHierarchy)
            return;

        if (flashRoutine != null)
            StopCoroutine(flashRoutine);

        flashRoutine = StartCoroutine(HitFeedbackRoutine(flashColor, scalePunch));
    }

    IEnumerator HitFeedbackRoutine(Color flashColor, float scalePunch)
    {
        float duration = 0.08f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float punch = Mathf.Lerp(scalePunch, 1f, t);

            if (feedback != null)
            {
                feedback.AddScaleMultiplier(punch, punch);
                feedback.SetFrameTint(flashColor, 1f - t, flashColor.a);
            }

            yield return null;
        }

        flashRoutine = null;
    }

    // ================= ALLY BUFFS =================

    float GetAllyDamageMultiplier()
    {
        if (GameManager.Instance == null)
            return 1f;

        float bestMultiplier = 1f;

        foreach (ShipMovement ship in GameManager.Instance.allShips)
        {
            if (ship == null || ship == movement || ship.empireIndex != movement.empireIndex)
                continue;

            ShipAbility[] allyAbilities = ship.GetComponents<ShipAbility>();
            for (int i = 0; i < allyAbilities.Length; i++)
            {
                if (allyAbilities[i] == null) continue;
                float multiplier = allyAbilities[i].GetAllyDamageMultiplier(transform.position);
                bestMultiplier = Mathf.Max(bestMultiplier, multiplier);
            }
        }

        return bestMultiplier;
    }

    float GetAllyAttackRateMultiplier()
    {
        if (GameManager.Instance == null)
            return 1f;

        float bestMultiplier = 1f;

        foreach (ShipMovement ship in GameManager.Instance.allShips)
        {
            if (ship == null || ship == movement || ship.empireIndex != movement.empireIndex)
                continue;

            ShipAbility[] allyAbilities = ship.GetComponents<ShipAbility>();
            for (int i = 0; i < allyAbilities.Length; i++)
            {
                if (allyAbilities[i] == null) continue;
                float multiplier = allyAbilities[i].GetAllyAttackRateMultiplier(transform.position);
                bestMultiplier = Mathf.Max(bestMultiplier, multiplier);
            }
        }

        return bestMultiplier;
    }

    float GetIncomingDamageMultiplier()
    {
        if (GameManager.Instance == null)
            return 1f;

        float bestMultiplier = 1f;

        foreach (ShipMovement ship in GameManager.Instance.allShips)
        {
            if (ship == null || ship == movement || ship.empireIndex != movement.empireIndex)
                continue;

            ShipAbility[] allyAbilities = ship.GetComponents<ShipAbility>();
            for (int i = 0; i < allyAbilities.Length; i++)
            {
                if (allyAbilities[i] == null) continue;
                float multiplier = allyAbilities[i].GetIncomingDamageMultiplier(transform.position);
                bestMultiplier = Mathf.Min(bestMultiplier, multiplier);
            }
        }

        return bestMultiplier;
    }

    // ================= EMP =================

    public void ApplyEMP(float duration, float speedMultiplier, float attackRateMultiplier)
    {
        empEndTime = Mathf.Max(empEndTime, Time.time + duration);
        empSpeedMultiplier = Mathf.Min(empSpeedMultiplier, speedMultiplier);
        empAttackRateMultiplier = Mathf.Min(empAttackRateMultiplier, attackRateMultiplier);
    }

    public float GetExternalSpeedMultiplier()
    {
        if (Time.time >= empEndTime)
        {
            empSpeedMultiplier = 1f;
            empAttackRateMultiplier = 1f;
            return 1f;
        }

        return empSpeedMultiplier;
    }

    float GetExternalAttackRateMultiplier()
    {
        if (Time.time >= empEndTime)
        {
            empSpeedMultiplier = 1f;
            empAttackRateMultiplier = 1f;
            return 1f;
        }

        return empAttackRateMultiplier;
    }

    // ================= CLOAK (INVISIBILIDAD) =================

    public void ApplyCloak(float duration)
    {
        cloakEndTime = Mathf.Max(cloakEndTime, Time.time + duration);
    }

    public bool IsCloaked()
    {
        return Time.time < cloakEndTime;
    }

    // ================= DEATH =================

    void Die(ShipCombat killer = null)
    {
        if (killer != null && movement != null)
        {
            ShipAbility[] killerAbilities = killer.GetComponents<ShipAbility>();
            for (int i = 0; i < killerAbilities.Length; i++)
            {
                if (killerAbilities[i] != null)
                    killerAbilities[i].OnEnemyKilled(movement);
            }
        }

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.shipDestroyed, false, Random.Range(0.85f, 1.15f));

        if (explosionPrefab != null)
            Instantiate(explosionPrefab, transform.position, Quaternion.identity);

        GameplayFeedbackEffects.SpawnExplosionBurst(transform.position, new Color(1f, 0.55f, 0.2f, 1f));

        Destroy(gameObject);
    }

    // ================= UTILS =================

    public float GetHealthPercent()
    {
        if (maxHealth <= 0f)
            return 0f;

        return currentHealth / maxHealth;
    }
}