using UnityEngine;

[CreateAssetMenu(fileName = "NewPlayerType", menuName = "Player/Player Type")]
public class PlayerType : ScriptableObject
{
    public string playerName;
    public int damage;
    public GameObject prefab;
}