using System;
using System.Collections.Generic;

/// <summary>
/// What the player has unlocked, what they are working towards, and which hat is on.
/// Focused time fills the current goal. Progress never goes down.
/// Reads and writes the SaveData directly; DuckArmyManager decides when to save it to disk.
/// </summary>
public class PlayerProgress
{
    private readonly GameCatalog catalog;
    private readonly SaveData data;

    public PlayerProgress(GameCatalog catalog, SaveData data)
    {
        this.catalog = catalog;
        this.data = data;
        EnsureGoal();
    }

    public event Action<UnlockableItem> Unlocked;
    public event Action Changed; // for UI: anything below may have a new value

    /// <summary>The locked item that focused time goes to. Null when everything is unlocked.</summary>
    public UnlockableItem Goal { get; private set; }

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

        Unlocked?.Invoke(item);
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
