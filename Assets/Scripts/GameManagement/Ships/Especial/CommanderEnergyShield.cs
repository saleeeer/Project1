using UnityEngine;

public class CommanderEnergyShield : ShipAbility
{
    [Header("Energy Shield")]
    public float shieldRadius = 6f;

    [Range(0.1f, 1f)]
    public float incomingDamageMultiplier = 0.65f;

    AbilityFeedback feedback;

    void Awake()
    {
        feedback = GetComponent<AbilityFeedback>();
    }

    void Start()
    {
        if (feedback != null)
        {
            feedback.SetPersistent(true);
            ForceShieldAboveShip();
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(
                AudioManager.Instance.energyShieldSound
            );
        }
    }

    void ForceShieldAboveShip()
    {
        SpriteRenderer shipRenderer = GetComponentInChildren<SpriteRenderer>();
        int baseOrder = shipRenderer != null ? shipRenderer.sortingOrder : 0;
        int layerId = shipRenderer != null ? shipRenderer.sortingLayerID : 0;

        foreach (Renderer r in feedback.GetComponentsInChildren<Renderer>(true))
        {
            if (r == shipRenderer) continue;
            r.sortingLayerID = layerId;
            r.sortingOrder = baseOrder + 5;
        }
    }

    public override float GetIncomingDamageMultiplier(Vector3 allyPosition)
    {
        float distance = Vector2.Distance(transform.position, allyPosition);

        if (distance <= shieldRadius)
        {
            return incomingDamageMultiplier;
        }

        return 1f;
    }
}