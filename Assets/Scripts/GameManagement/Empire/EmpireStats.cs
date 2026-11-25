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

   
    public float GetIncomeMultiplier()
    {
        return Mathf.Clamp(0.5f + (intelligence * 0.25f), 0.5f, 4f);
    }
}