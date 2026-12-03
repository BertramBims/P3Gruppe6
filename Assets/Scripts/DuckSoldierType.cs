using UnityEngine;

[CreateAssetMenu(fileName = "NewDuckSoldier", menuName = "DuckArmy/Soldier Type")]
public class DuckSoldierType : UnlockableItem
{
    [Header("Duck")]
    public string soldierName;
    public Sprite portrait;

    [Tooltip("What this duck looks like in battle.")]
    public GameObject battlePrefab;

    [Header("Levels")]
    public int maxLevel = 50;
    public int baseXPPerLevel = 100;
    public float xpGrowth = 1.15f;

    [Tooltip("Extra damage for every level above 1. 0.03 = 3%.")]
    [Range(0f, 0.2f)] public float damagePerLevel = 0.03f;

    public override string DisplayName => soldierName;

    /// <summary>Total XP required to reach the given level. Level 1 is free.</summary>
    public int XPRequiredForLevel(int level)
    {
        // Cumulative sum of the growth curve up to this level.
        float total = 0;
        for (int i = 1; i < level; i++)
            total += baseXPPerLevel * Mathf.Pow(xpGrowth, i - 1);
        return Mathf.RoundToInt(total);
    }

    public float DamageMultiplierAtLevel(int level)
    {
        return 1f + damagePerLevel * (level - 1);
    }
}
