using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>One row in a list of hats or ducks: name, bonus, progress and a button. UnlockList decides what the button does.</summary>
public class UnlockCard : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text bonusText;

    [Header("Progress (hidden when unlocked)")]
    [SerializeField] private GameObject progressGroup;
    [SerializeField] private Image progressFill;
    [SerializeField] private TMP_Text progressText;

    [Header("Button")]
    [SerializeField] private Button button;
    [SerializeField] private TMP_Text buttonText;

    public event Action<UnlockCard> Clicked;
    public event Action<UnlockCard, bool> HoverChanged; // true when the mouse enters

    public UnlockableItem Item { get; private set; }

    private void Awake()
    {
        button.onClick.AddListener(() => Clicked?.Invoke(this));
    }

    public void Setup(UnlockableItem item)
    {
        Item = item;
        nameText.text = item.DisplayName;
        bonusText.text = item is HatType hat ? hat.BonusText : "";
    }

    public void Refresh(PlayerProgress progress)
    {
        bool isUnlocked = progress.IsUnlocked(Item);
        bool isGoal = progress.Goal == Item;

        progressGroup.SetActive(!isUnlocked);
        progressFill.fillAmount = progress.GetFraction(Item);
        progressText.text = progress.GetMinutesText(Item);

        // The current goal has nothing to click: you change goal by picking another one.
        button.interactable = !isGoal;

        if (isUnlocked)
        {
            buttonText.text = progress.EquippedHat == Item ? "TAKE OFF" : "WEAR";
        }
        else
        {
            buttonText.text = isGoal ? "CURRENT GOAL" : "SET AS GOAL";
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        HoverChanged?.Invoke(this, true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        HoverChanged?.Invoke(this, false);
    }
}
