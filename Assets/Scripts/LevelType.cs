using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One level: where it takes place and its crab hordes, in the order the player meets them.
/// After the last horde the list starts again, with tougher crabs that give more XP.
/// The order of the levels themselves is in the GameCatalog.
/// </summary>
[CreateAssetMenu(fileName = "Level-New", menuName = "Enemy/Level")]
public class LevelType : ScriptableObject
{
    [Serializable]
    public struct CrabGroup
    {
        public GameObject prefab;
        [Min(1)] public int count;
    }

    [Serializable]
    public class Horde
    {
        [Tooltip("The first group stands in the middle, so put a boss first.")]
        [SerializeField] private CrabGroup[] groups;

        public IReadOnlyList<CrabGroup> Groups => groups;

        public bool HasBoss
        {
            get
            {
                foreach (CrabGroup group in groups)
                {
                    if (group.prefab != null && group.prefab.TryGetComponent(out BossCrab _)) return true;
                }

                return false;
            }
        }
    }

    [SerializeField] private string displayName;

    [Tooltip("The world this level takes place in. Empty = the one that is already in the battle scene.")]
    [SerializeField] private LevelEnvironment environment;

    [Tooltip("What crab health and XP are multiplied by in the whole level.")]
    [SerializeField, Min(0.1f)] private float baseStrength = 1f;

    [SerializeField] private Horde[] hordes;

    [Tooltip("Extra crab health and XP every time the list starts again. 0.5 = 50% more the second time, 100% more the third time.")]
    [SerializeField, Min(0f)] private float growthPerRound = 0.5f;

    public string DisplayName => displayName;
    public LevelEnvironment Environment => environment;

    /// <summary>The save file uses the ASSET NAME, so renaming the asset makes players lose it.</summary>
    public string Id => name;

    /// <summary>Horde numbers start at 1 and never run out.</summary>
    public Horde GetHorde(int number)
    {
        return hordes[(number - 1) % hordes.Length];
    }

    /// <summary>What crab health and XP are multiplied by in this horde.</summary>
    public float GetStrength(int number)
    {
        int round = (number - 1) / hordes.Length;
        return baseStrength * (1f + (growthPerRound * round));
    }

    /// <summary>0 = this horde has a boss, 1 = the next one does. -1 = this level has no boss.</summary>
    public int GetHordesUntilBoss(int number)
    {
        for (int i = 0; i < hordes.Length; i++)
        {
            if (GetHorde(number + i).HasBoss) return i;
        }

        return -1;
    }
}
