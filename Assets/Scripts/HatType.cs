using UnityEngine;

public enum HatBonus
{
    Damage,
    AttackSpeed,
    MoveSpeed,
    XP
}

/// <summary>A hat a hero can wear. It gives the whole army a small bonus.</summary>
[CreateAssetMenu(fileName = "NewHat", menuName = "DuckArmy/Hat")]
public class HatType : UnlockableItem
{
    [Header("Hat")]
    [SerializeField] private string hatName;
    [SerializeField] private GameObject prefab;

    [Header("Bonus")]
    [SerializeField] private HatBonus bonus;

    [Tooltip("0.1 = 10% more.")]
    [SerializeField, Range(0f, 0.5f)] private float bonusAmount = 0.1f;

    [Header("Fit on the head")]
    [Tooltip("Measured from the hero's hat socket, at the top of the head. Z is towards the face.")]
    [SerializeField] private Vector3 fitPosition;
    [SerializeField] private Vector3 fitRotation;
    [SerializeField, Min(0.01f)] private float fitScale = 1f;

    public override string DisplayName => hatName;
    public GameObject Prefab => prefab;
    public HatBonus Bonus => bonus;
    public float BonusAmount => bonusAmount;
    public Vector3 FitPosition => fitPosition;
    public Vector3 FitRotation => fitRotation;
    public float FitScale => fitScale;

    /// <summary>For the menu, e.g. "+10% damage".</summary>
    public string BonusText => $"+{Mathf.RoundToInt(bonusAmount * 100f)}% {GetBonusLabel()}";

    private string GetBonusLabel()
    {
        switch (bonus)
        {
            case HatBonus.Damage: return "damage";
            case HatBonus.AttackSpeed: return "attack speed";
            case HatBonus.MoveSpeed: return "move speed";
            case HatBonus.XP: return "XP";
            default: return bonus.ToString();
        }
    }
}
