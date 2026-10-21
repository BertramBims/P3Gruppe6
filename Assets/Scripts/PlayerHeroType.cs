using UnityEngine;

[CreateAssetMenu(fileName = "NewHeroType", menuName = "Player/Hero Type")]
public class PlayerHeroType : ScriptableObject
{
    public string playerName;
    public float damageMultiplier;
}