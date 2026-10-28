using System;
using UnityEngine;

public class DuckArmyManager : MonoBehaviour
{
    public static DuckArmyManager Instance { get; private set; }

    // All soldier types defined in the editor.
    public DuckSoldierType[] soldierTypes;

    // The player's owned soldiers (loaded from save).
    public DuckSoldierInstance[] ownedSoldiers;

    public event Action<DuckSoldierInstance, int> OnLevelUp; // soldier, newLevel

    public DuckSoldierCard[] cards;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        var data = SaveSystem.Load();
        if (data != null && data.soldiers != null)
            ownedSoldiers = data.soldiers;
        else
            ownedSoldiers = new[] { new DuckSoldierInstance { typeId = "Duck-Private", level = 1 } };

        RefreshAllCards();
        OnLevelUp += (s, lvl) =>
        {
            RefreshAllCards();
            // Find the card for this soldier and play its animation.
            foreach (var card in cards)
            {
                var fb = card.GetComponent<LevelUpFeedback>();
                var cardSoldier = card.GetComponent<DuckSoldierCard>();
                if (fb != null && cardSoldier != null && cardSoldier.soldier == s)
                {
                    fb.PlayLevelUp();
                    break;
                } 
            }
        };
    }

    private void OnEnable()
    {
        RefreshAllCards();
    }

    public void RefreshAllCards()
    {
        for (int i = 0; i < cards.Length; i++)
        {
            if (i < ownedSoldiers.Length)
            {
                cards[i].gameObject.SetActive(true);
                cards[i].Setup(ownedSoldiers[i], GetType(ownedSoldiers[i].typeId));
            } else
            {
                cards[i].gameObject.SetActive(false);
            }
        }
        Debug.Log("Refreshed");
    }

    public DuckSoldierType GetType(string id)
    {
        foreach (var t in soldierTypes)
            if (t.name == id) return t;
        return null;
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
            OnLevelUp?.Invoke(soldier, soldier.level);
        }

        RefreshAllCards();

        SaveSystem.Save(this);
    }
}
