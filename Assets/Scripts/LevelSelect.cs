using System.Collections.Generic;
using UnityEngine;

/// <summary>Makes a card in the menu for every level in the GameCatalog, and selects the one that is clicked.</summary>
public class LevelSelect : MonoBehaviour
{
    [SerializeField] private LevelCard cardPrefab;
    [SerializeField] private Transform cardParent;
    [SerializeField] private AudioClip clickSound;

    private readonly List<LevelCard> cards = new List<LevelCard>();

    private PlayerProgress Progress => DuckArmyManager.Instance.Progress;

    private void Start()
    {
        foreach (LevelType level in DuckArmyManager.Instance.Catalog.Levels)
        {
            LevelCard card = Instantiate(cardPrefab, cardParent);
            card.Setup(level);
            card.Clicked += HandleClicked;
            cards.Add(card);
        }

        Progress.Changed += Refresh;
        Refresh();
    }

    private void OnDestroy()
    {
        if (DuckArmyManager.Instance != null) Progress.Changed -= Refresh;
    }

    private void Refresh()
    {
        foreach (LevelCard card in cards)
        {
            card.Refresh(Progress);
        }
    }

    private void HandleClicked(LevelCard card)
    {
        if (clickSound != null && AudioManager.Instance != null) AudioManager.Instance.PlaySfxClip(clickSound);

        DuckArmyManager.Instance.SelectLevel(card.Level);
    }
}
