using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Holds the player's ducks and unlocks, and saves them. There is one per scene in the editor,
/// but the first one to load survives scene changes and the others hand over their cards to it.
/// </summary>
[DefaultExecutionOrder(-100)] // before the battle scene builds the army
public class DuckArmyManager : MonoBehaviour
{
    public static DuckArmyManager Instance { get; private set; }

    [Tooltip("Every duck, hat and level in the game.")]
    [SerializeField] private GameCatalog catalog;

    // The player's owned soldiers (loaded from save).
    [NonSerialized] public DuckSoldierInstance[] ownedSoldiers = new DuckSoldierInstance[0];

    public event Action<DuckSoldierInstance, int> OnLevelUp; // soldier, newLevel

    [Tooltip("The cards in THIS scene.")]
    public DuckSoldierCard[] cards;

    [Tooltip("On: the cards show the ducks in the army. Off: every duck the player owns.")]
    [SerializeField] private bool cardsShowArmyOnly;

    private SaveData data;

    public GameCatalog Catalog => catalog;
    public PlayerProgress Progress { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            // The surviving manager's cards were destroyed together with the old scene: give it ours.
            Instance.UseCards(cards, cardsShowArmyOnly);
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        data = SaveSystem.Load();
        ownedSoldiers = data.soldiers;

        Progress = new PlayerProgress(catalog, data);
        Progress.Unlocked += HandleUnlocked;

        // Every unlocked duck type needs a soldier that can level up.
        foreach (DuckSoldierType type in catalog.Ducks)
        {
            if (type != null && Progress.IsUnlocked(type)) AddSoldier(type);
        }

        RefreshAllCards();
    }

    private void UseCards(DuckSoldierCard[] newCards, bool showArmyOnly)
    {
        cards = newCards;
        cardsShowArmyOnly = showArmyOnly;
        RefreshAllCards();
    }

    public void RefreshAllCards()
    {
        List<DuckSoldierInstance> soldiers = cardsShowArmyOnly
            ? GetArmySoldiers()
            : new List<DuckSoldierInstance>(ownedSoldiers);

        for (int i = 0; i < cards.Length; i++)
        {
            if (cards[i] == null) continue;

            if (i < soldiers.Count)
            {
                cards[i].Setup(soldiers[i], GetType(soldiers[i].typeId));
                cards[i].gameObject.SetActive(true);
            }
            else
            {
                cards[i].gameObject.SetActive(false);
            }
        }
    }

    public DuckSoldierType GetType(string id)
    {
        return catalog.Find(id) as DuckSoldierType;
    }

    /// <summary>The player's own duck of this type, or null if they don't have it.</summary>
    public DuckSoldierInstance GetSoldier(DuckSoldierType type)
    {
        foreach (DuckSoldierInstance soldier in ownedSoldiers)
        {
            if (soldier.typeId == type.Id) return soldier;
        }

        return null;
    }

    /// <summary>The player's own duck for every type in the army.</summary>
    public List<DuckSoldierInstance> GetArmySoldiers()
    {
        List<DuckSoldierInstance> soldiers = new List<DuckSoldierInstance>();

        foreach (DuckSoldierType type in Progress.Army)
        {
            DuckSoldierInstance soldier = GetSoldier(type);
            if (soldier != null) soldiers.Add(soldier);
        }

        return soldiers;
    }

    public void GrantXP(DuckSoldierInstance soldier, int amount)
    {
        var type = GetType(soldier.typeId);
        if (type == null) return;

        soldier.xp += amount;

        // Level up as many times as earned.
        while (soldier.level < type.maxLevel &&
            soldier.xp >= type.XPRequiredForLevel(soldier.level + 1))
        {
            soldier.level++;
            PlayLevelUp(soldier);
            OnLevelUp?.Invoke(soldier, soldier.level);
        }

        RefreshAllCards();
        Save();
    }

    public void AddFocusedTime(float seconds)
    {
        Progress.AddFocusedTime(seconds);
        Save();
    }

    /// <summary>Picks what focused time is spent on, and saves the choice.</summary>
    public void SetGoal(UnlockableItem item)
    {
        if (Progress.TrySetGoal(item)) Save();
    }

    /// <summary>Puts a duck type in the army, or takes it out, and saves the choice.</summary>
    public void ToggleInArmy(DuckSoldierType type)
    {
        bool hasChanged = Progress.IsInArmy(type)
            ? Progress.TryRemoveFromArmy(type)
            : Progress.TryAddToArmy(type);

        if (hasChanged) Save();
    }

    /// <summary>Puts a hat on the hero, or takes it off with null, and saves the choice.</summary>
    public void EquipHat(HatType hat)
    {
        if (Progress.TryEquipHat(hat)) Save();
    }

    /// <summary>Picks where the next battle takes place, and saves the choice.</summary>
    public void SelectLevel(LevelType level)
    {
        if (Progress.TrySelectLevel(level)) Save();
    }

    /// <summary>Unlocks the next level the first time, and saves it.</summary>
    public void BeatLevel(LevelType level)
    {
        if (Progress.TryBeatLevel(level)) Save();
    }

    public void Save()
    {
        data.soldiers = ownedSoldiers;
        SaveSystem.Save(data);
    }

    private void HandleUnlocked(UnlockableItem item)
    {
        if (item is DuckSoldierType type)
        {
            AddSoldier(type);
            RefreshAllCards();
        }
    }

    private void AddSoldier(DuckSoldierType type)
    {
        if (GetSoldier(type) != null) return;

        Array.Resize(ref ownedSoldiers, ownedSoldiers.Length + 1);
        ownedSoldiers[^1] = new DuckSoldierInstance { typeId = type.Id };
    }

    private void PlayLevelUp(DuckSoldierInstance soldier)
    {
        foreach (DuckSoldierCard card in cards)
        {
            // A coroutine can't start on a card that isn't showing.
            if (card == null || card.soldier != soldier || !card.isActiveAndEnabled) continue;

            if (card.TryGetComponent(out LevelUpFeedback feedback)) feedback.PlayLevelUp();
            return;
        }
    }
}
