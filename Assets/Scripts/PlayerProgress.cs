using System;
using System.Collections.Generic;

/// <summary>
/// What the player has unlocked and beaten, what they are working towards, and which hat is on.
/// Focused time fills the current goal. Progress never goes down.
/// Reads and writes the SaveData directly; DuckArmyManager decides when to save it to disk.
/// </summary>
public class PlayerProgress
{
    private readonly GameCatalog catalog;
    private readonly SaveData data;
    private readonly List<DuckSoldierType> army = new List<DuckSoldierType>();

    public PlayerProgress(GameCatalog catalog, SaveData data)
    {
        this.catalog = catalog;
        this.data = data;
        EnsureGoal();
        LoadArmy();
        LoadSelectedLevel();
    }

    public event Action<UnlockableItem> Unlocked;
    public event Action<LevelType> LevelUnlocked;
    public event Action Changed; // for UI: anything below may have a new value

    /// <summary>The locked item that focused time goes to. Null when everything is unlocked.</summary>
    public UnlockableItem Goal { get; private set; }

    /// <summary>The duck types the player brings to battle. Never empty.</summary>
    public IReadOnlyList<DuckSoldierType> Army => army;

    /// <summary>The level the next battle takes place in. Null only if the catalog has no levels.</summary>
    public LevelType SelectedLevel { get; private set; }

    public int MaxArmyTypes => catalog.MaxArmyTypes;
    public int ArmySize => catalog.GetArmySize(army.Count);
    public bool IsArmyFull => army.Count >= MaxArmyTypes;

    public float TotalFocusedSeconds => data.totalFocusedSeconds;

    public HatType EquippedHat
    {
        get
        {
            HatType hat = catalog.Find(data.equippedHatId) as HatType;
            return hat != null && IsUnlocked(hat) ? hat : null;
        }
    }

    /// <summary>What to multiply a stat with: 1.1 if the hat gives 10% more of it, otherwise 1.</summary>
    public float GetHatMultiplier(HatBonus bonus)
    {
        HatType hat = EquippedHat;
        return hat != null && hat.Bonus == bonus ? 1f + hat.BonusAmount : 1f;
    }

    public bool IsUnlocked(UnlockableItem item)
    {
        return item.OwnedFromStart || data.unlockedIds.Contains(item.Id);
    }

    /// <summary>Focused seconds put into this item so far.</summary>
    public float GetSeconds(UnlockableItem item)
    {
        if (IsUnlocked(item)) return item.SecondsToUnlock;

        UnlockProgress entry = FindEntry(item);
        return entry != null ? entry.focusedSeconds : 0f;
    }

    /// <summary>0 to 1, for progress bars.</summary>
    public float GetFraction(UnlockableItem item)
    {
        return Math.Min(1f, GetSeconds(item) / item.SecondsToUnlock);
    }

    /// <summary>For the UI, e.g. "5 / 90 focused minutes".</summary>
    public string GetMinutesText(UnlockableItem item)
    {
        int minutes = (int)(GetSeconds(item) / 60f);
        int needed = (int)Math.Ceiling(item.SecondsToUnlock / 60f);
        return $"{minutes} / {needed} focused minutes";
    }

    /// <summary>Switches goal. The old goal keeps the progress it already had.</summary>
    public bool TrySetGoal(UnlockableItem item)
    {
        if (item == null || IsUnlocked(item)) return false;

        Goal = item;
        data.goalId = item.Id;
        Changed?.Invoke();
        return true;
    }

    /// <summary>Puts a hat on, or takes it off with null.</summary>
    public bool TryEquipHat(HatType hat)
    {
        if (hat != null && !IsUnlocked(hat)) return false;

        data.equippedHatId = hat != null ? hat.Id : "";
        Changed?.Invoke();
        return true;
    }

    public bool IsInArmy(DuckSoldierType duck)
    {
        return army.Contains(duck);
    }

    /// <summary>How many ducks of the type in this slot. The army is split evenly, and the first slots get the odd ones.</summary>
    public int GetArmyCount(int slot)
    {
        int count = ArmySize / army.Count;
        return slot < ArmySize % army.Count ? count + 1 : count;
    }

    public bool TryAddToArmy(DuckSoldierType duck)
    {
        if (!AddToArmy(duck)) return false;

        Changed?.Invoke();
        return true;
    }

    public bool TryRemoveFromArmy(DuckSoldierType duck)
    {
        // There must always be someone left to fight.
        if (army.Count <= 1 || !army.Remove(duck)) return false;

        data.armyIds.Remove(duck.Id);
        Changed?.Invoke();
        return true;
    }

    public bool IsLevelBeaten(LevelType level)
    {
        return data.beatenLevelIds.Contains(level.Id);
    }

    /// <summary>The first level is always open. The others open when the one before them is beaten.</summary>
    public bool IsLevelUnlocked(LevelType level)
    {
        LevelType previous = GetPreviousLevel(level);
        return previous == null || IsLevelBeaten(previous);
    }

    /// <summary>Null for the first level.</summary>
    public LevelType GetPreviousLevel(LevelType level)
    {
        return GetLevelBeside(level, -1);
    }

    public bool TrySelectLevel(LevelType level)
    {
        if (level == null || level == SelectedLevel || !IsLevelUnlocked(level)) return false;

        SelectedLevel = level;
        data.selectedLevelId = level.Id;
        Changed?.Invoke();
        return true;
    }

    /// <summary>Returns false if the level was already beaten.</summary>
    public bool TryBeatLevel(LevelType level)
    {
        if (IsLevelBeaten(level)) return false;

        data.beatenLevelIds.Add(level.Id);
        LevelType next = GetLevelBeside(level, 1);

        if (next != null)
        {
            // The next session starts in the new level, unless the player picks another one.
            TrySelectLevel(next);
            LevelUnlocked?.Invoke(next);
        }

        Changed?.Invoke();
        return true;
    }

    public void AddFocusedTime(float seconds)
    {
        if (seconds <= 0f) return;

        data.totalFocusedSeconds += seconds;

        // Time left over after an unlock goes to the next goal, so no focused time is wasted.
        while (seconds > 0f && Goal != null)
        {
            UnlockProgress entry = FindEntry(Goal);

            if (entry == null)
            {
                entry = new UnlockProgress { id = Goal.Id };
                data.unlockProgress.Add(entry);
            }

            float needed = Goal.SecondsToUnlock - entry.focusedSeconds;

            if (seconds < needed)
            {
                entry.focusedSeconds += seconds;
                break;
            }

            seconds -= Math.Max(0f, needed);
            UnlockGoal(entry);
        }

        Changed?.Invoke();
    }

    private void UnlockGoal(UnlockProgress entry)
    {
        UnlockableItem item = Goal;

        data.unlockedIds.Add(item.Id);
        data.unlockProgress.Remove(entry);
        data.goalId = "";
        EnsureGoal();

        // A new duck joins right away if there is room. In the menu the player can change it.
        if (item is DuckSoldierType duck) AddToArmy(duck);

        Unlocked?.Invoke(item);
    }

    private bool AddToArmy(DuckSoldierType duck)
    {
        if (duck == null || IsArmyFull || IsInArmy(duck) || !IsUnlocked(duck)) return false;

        army.Add(duck);
        data.armyIds.Add(duck.Id);
        return true;
    }

    private void LoadArmy()
    {
        // Rebuilt from scratch, so ducks that were removed from the game disappear from the save too.
        List<string> savedIds = new List<string>(data.armyIds);
        data.armyIds.Clear();

        foreach (string id in savedIds)
        {
            AddToArmy(catalog.Find(id) as DuckSoldierType);
        }

        if (army.Count > 0) return;

        // New game, or a save from before armies existed: bring everything the player has.
        foreach (DuckSoldierType duck in catalog.Ducks)
        {
            AddToArmy(duck);
        }
    }

    private void LoadSelectedLevel()
    {
        foreach (LevelType level in catalog.Levels)
        {
            // The first one is the fallback, for a new game or a level that was removed from the game.
            if (SelectedLevel == null || (level.Id == data.selectedLevelId && IsLevelUnlocked(level)))
            {
                SelectedLevel = level;
            }
        }
    }

    private LevelType GetLevelBeside(LevelType level, int offset)
    {
        IReadOnlyList<LevelType> levels = catalog.Levels;

        for (int i = 0; i < levels.Count; i++)
        {
            int other = i + offset;
            if (levels[i] == level && other >= 0 && other < levels.Count) return levels[other];
        }

        return null;
    }

    // There is always a goal while something is locked: the saved one, or else the quickest to unlock.
    private void EnsureGoal()
    {
        Goal = catalog.Find(data.goalId);

        if (Goal != null && !IsUnlocked(Goal)) return;

        Goal = null;

        foreach (UnlockableItem item in catalog.AllItems)
        {
            if (!IsUnlocked(item) && (Goal == null || item.SecondsToUnlock < Goal.SecondsToUnlock))
            {
                Goal = item;
            }
        }

        data.goalId = Goal != null ? Goal.Id : "";
    }

    private UnlockProgress FindEntry(UnlockableItem item)
    {
        List<UnlockProgress> entries = data.unlockProgress;

        foreach (UnlockProgress entry in entries)
        {
            if (entry.id == item.Id) return entry;
        }

        return null;
    }
}
