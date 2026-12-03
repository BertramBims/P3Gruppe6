using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The button on a duck's card that puts it in the army or takes it out. Put it on the card.</summary>
[RequireComponent(typeof(DuckSoldierCard))]
public class ArmyCardButton : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private TMP_Text buttonText;
    [SerializeField] private AudioClip clickSound;

    private DuckSoldierCard card;

    private PlayerProgress Progress => DuckArmyManager.Instance.Progress;

    private void Awake()
    {
        card = GetComponent<DuckSoldierCard>();
        button.onClick.AddListener(HandleClicked);
    }

    private void OnEnable()
    {
        Progress.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (DuckArmyManager.Instance != null) Progress.Changed -= Refresh;
    }

    private void Refresh()
    {
        DuckSoldierType duck = card.Type;
        if (duck == null) return;

        bool isInArmy = Progress.IsInArmy(duck);

        // An army needs at least one duck type.
        button.interactable = isInArmy ? Progress.Army.Count > 1 : !Progress.IsArmyFull;

        if (isInArmy) buttonText.text = Progress.Army.Count > 1 ? "REMOVE" : "IN ARMY";
        else buttonText.text = Progress.IsArmyFull ? "ARMY FULL" : "ADD";
    }

    private void HandleClicked()
    {
        if (clickSound != null && AudioManager.Instance != null) AudioManager.Instance.PlaySfxClip(clickSound);

        DuckArmyManager.Instance.ToggleInArmy(card.Type);
    }
}
