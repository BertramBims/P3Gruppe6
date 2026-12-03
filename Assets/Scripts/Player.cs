using UnityEngine;

public class Player : MonoBehaviour
{
    public PlayerType playerType;

    [Tooltip("Which duck in the player's army this is. Its level decides how much extra damage it does.")]
    public DuckSoldierType soldierType;
}
