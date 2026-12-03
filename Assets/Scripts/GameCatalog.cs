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
