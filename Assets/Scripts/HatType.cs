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

    public override string DisplayName => hatName;
    public GameObject Prefab => prefab;
    public HatBonus Bonus => bonus;
    public float BonusAmount => bonusAmount;
}
