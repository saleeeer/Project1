using UnityEngine;

[System.Serializable]
public class EmpireStats
{
    public float power = 1f;
    public float defense = 1f;
    public float accuracy = 1f;
    public float morale = 1f;
    public float intelligence = 1f;

    public EmpireStats Clone()
    {
        return new EmpireStats
        {
            power = power,
            defense = defense,
            accuracy = accuracy,
            morale = morale,
            intelligence = intelligence
        };
    }

    public void ClampMinimums(float minValue = 0.2f)
    {
        power = Mathf.Max(minValue, power);
        defense = Mathf.Max(minValue, defense);
        accuracy = Mathf.Max(minValue, accuracy);
        morale = Mathf.Max(minValue, morale);
        intelligence = Mathf.Max(minValue, intelligence);
    }

    // Multiplicador basado en Autoestima (Moral):
    // morale >= 2.0 => 1.0 (sin penalizacion)
    // morale < 2.0  => penaliza proporcionalmente al resto de las stats (minimo 0.5x)
    public float GetMoralePenaltyMultiplier()
    {
        if (morale >= 2f)
            return 1f;

        return Mathf.Clamp(0.5f + (morale * 0.25f), 0.5f, 1f);
    }

    // Aplica la penalizacion de moral al resto de las estadisticas
    public void ApplyMoralePenalty()
    {
        float mult = GetMoralePenaltyMultiplier();
        if (mult >= 1f)
            return;

        power *= mult;
        defense *= mult;
        accuracy *= mult;
        intelligence *= mult;
    }

    // Mantenemos el metodo por compatibilidad si algun otro script lo llama
    public float GetGlobalMultiplier()
    {
        return Mathf.Clamp(0.5f + (morale * 0.25f), 0.5f, 2f);
    }

    public float GetCritChance()
    {
        return Mathf.Clamp(accuracy * 0.10f, 0.05f, 0.75f);
    }

    public float GetCritDamageMultiplier()
    {
        return Mathf.Clamp(1.25f + (accuracy * 0.25f), 1.5f, 3.5f);
    }

    // Aumentado: cada punto de Inteligencia multiplica mucho mas los creditos
    public float GetIncomeMultiplier()
    {
        return Mathf.Clamp(0.5f + (intelligence * 0.75f), 0.5f, 10f);
    }
}