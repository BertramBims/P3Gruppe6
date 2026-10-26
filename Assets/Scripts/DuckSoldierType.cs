using UnityEngine;

[CreateAssetMenu(fileName = "NewDuckSoldier", menuName = "DuckArmy/Soldier Type")]
public class DuckSoldierType : ScriptableObject
{
    public string soldierName;
    public Sprite portrait;
    public int maxLevel = 50;
    public int baseXPPerLevel = 100;
    public float xpGrowth = 1.15f;

    /// <summary>Total XP required to reach the given level.</summary>
    public int XPRequiredForLevel(int level)
    {
        // Cumulative sum of the growth curve up to this level.
        float total = 0;
        for (int i = 0; i < level; i++)
            total += baseXPPerLevel * Mathf.Pow(xpGrowth, i - 1);
        return Mathf.RoundToInt(total);
    }
}
