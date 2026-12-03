using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Fills a menu list with every hat, or every locked duck, from the GameCatalog.
/// Locked items can be picked as the goal, and unlocked hats can be worn.
/// </summary>
public class UnlockList : MonoBehaviour
{
    private enum Content
    {
        Hats,
        LockedDucks
    }

    [SerializeField] private Content content;
    [SerializeField] private UnlockCard cardPrefab;
    [SerializeField] private Transform cardParent;
    [SerializeField] private AudioClip clickSound;

    [Tooltip("Optional. This hero tries on the hat the mouse is over.")]
    [SerializeField] private HeroHat previewHero;

    [Tooltip("Optional. Shows the duck the mouse is over next to the army.")]
    [SerializeField] private ArmyView previewArmy;

    private readonly List<UnlockCard> cards = new List<UnlockCard>();

    private PlayerProgress Progress => DuckArmyManager.Instance.Progress;

    private void Start()
    {
        GameCatalog catalog = DuckArmyManager.Instance.Catalog;

        IReadOnlyList<UnlockableItem> items = content == Content.Hats ? catalog.Hats : catalog.Ducks;

        foreach (UnlockableItem item in items)
        {
            if (item != null) AddCard(item);
        }

        Progress.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        // The menu can close while the mouse is still over a card.
        if (previewHero != null && DuckArmyManager.Instance != null) previewHero.ShowEquipped();
    }

    private void OnDestroy()
    {
        if (DuckArmyManager.Instance != null) Progress.Changed -= Refresh;
    }

    private void AddCard(UnlockableItem item)
    {
        UnlockCard card = Instantiate(cardPrefab, cardParent);
        card.Setup(item);
        card.Clicked += HandleClicked;
        card.HoverChanged += HandleHoverChanged;
        cards.Add(card);
    }

    private void Refresh()
    {
        foreach (UnlockCard card in cards)
        {
            // Ducks the player owns have their own card with level and XP.
            bool isVisible = content == Content.Hats || !Progress.IsUnlocked(card.Item);

            card.gameObject.SetActive(isVisible);
            if (isVisible) card.Refresh(Progress);
        }
    }

    private void HandleClicked(UnlockCard card)
    {
        if (clickSound != null && AudioManager.Instance != null) AudioManager.Instance.PlaySfxClip(clickSound);

        if (!Progress.IsUnlocked(card.Item))
        {
            DuckArmyManager.Instance.SetGoal(card.Item);
        }
        else if (card.Item is HatType hat)
        {
            DuckArmyManager.Instance.EquipHat(Progress.EquippedHat == hat ? null : hat);
        }
    }

    private void HandleHoverChanged(UnlockCard card, bool isHovered)
    {
        if (previewArmy != null) previewArmy.Preview(isHovered ? card.Item as DuckSoldierType : null);

        if (previewHero == null) return;

        if (isHovered) previewHero.Show(card.Item as HatType);
        else previewHero.ShowEquipped();
    }
}
