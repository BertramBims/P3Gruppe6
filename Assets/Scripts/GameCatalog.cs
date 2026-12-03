using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The one list of every duck and hat in the game. Add new ones here and the rest of the game finds them.
/// </summary>
[CreateAssetMenu(fileName = "GameCatalog", menuName = "DuckArmy/Game Catalog")]
public class GameCatalog : ScriptableObject
{
    [SerializeField] private DuckSoldierType[] ducks;
    [SerializeField] private HatType[] hats;

    [Header("Army")]
    [Tooltip("How many different duck types the player can bring.")]
    [SerializeField, Range(1, 3)] private int maxArmyTypes = 3;

    [Tooltip("Ducks in an army with only one type.")]
    [SerializeField, Range(1, 25)] private int baseArmySize = 12;

    [Tooltip("More ducks for every extra type.")]
    [SerializeField, Min(0)] private int ducksPerExtraType = 4;

    public int MaxArmyTypes => maxArmyTypes;
    public int DucksPerExtraType => ducksPerExtraType;

    public IReadOnlyList<DuckSoldierType> Ducks => ducks;
    public IReadOnlyList<HatType> Hats => hats;

    public IEnumerable<UnlockableItem> AllItems
    {
        get
        {
            foreach (DuckSoldierType duck in ducks)
            {
                if (duck != null) yield return duck;
            }

            foreach (HatType hat in hats)
            {
                if (hat != null) yield return hat;
            }
        }
    }

    public int GetArmySize(int typeCount)
    {
        return baseArmySize + (ducksPerExtraType * (typeCount - 1));
    }

    /// <summary>Returns null if nothing has this id, e.g. because it was removed from the game.</summary>
    public UnlockableItem Find(string id)
    {
        foreach (UnlockableItem item in AllItems)
        {
            if (item.Id == id) return item;
        }

        return null;
    }
}
