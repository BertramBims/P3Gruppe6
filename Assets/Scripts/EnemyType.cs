using UnityEngine;

[CreateAssetMenu(fileName = "NewEnemyType", menuName = "Enemy/Enemy Type")]
public class EnemyType : ScriptableObject
{
    public int health;
    public int xp;

    [Range(0f, 100f)]
    public float lootDropChance;
}