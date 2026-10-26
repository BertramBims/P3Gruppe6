using System;

[Serializable]
public class DuckSoldierInstance
{
    public string typeId;
    public int level = 1;
    public int xp = 0;

    public int XPCapForNextLevel(DuckSoldierType type)
    {
        return type.XPRequiredForLevel(level + 1) - type.XPRequiredForLevel(level);
    }

    public int XPIntoCurrentLevel(DuckSoldierType type)
    {
        return xp - type.XPRequiredForLevel(level);
    }
}
