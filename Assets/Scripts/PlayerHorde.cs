using System.Collections.Generic;
using UnityEngine;

public class PlayerHorde : MonoBehaviour
{
    [SerializeField] private List<PlayerType> playerTypes = new List<PlayerType>();
    [SerializeField] private int gridColumns = 2;
    [SerializeField] private float spacing = 1.5f;

    private List<Player> players = new List<Player>();

    void Awake()
    {
        BuildHorde();
    }

    private void BuildHorde()
    {
        players.Clear();

        if (playerTypes == null || playerTypes.Count == 0)
        {
            Debug.LogWarning("PlayerHorde: No player types assigned.");
            return;
        }

        int rowCount = Mathf.CeilToInt(playerTypes.Count / (float)gridColumns);

        for (int i = 0; i < playerTypes.Count; i++)
        {
            PlayerType type = playerTypes[i];

            if (type == null || type.prefab == null)
            {
                Debug.LogWarning($"PlayerHorde: Player type at index {i} is missing its prefab.");
                continue;
            }

            GameObject playerObject = Instantiate(type.prefab, transform);
            Player player = playerObject.GetComponent<Player>();

            if (player == null)
            {
                player = playerObject.AddComponent<Player>();
            }

            player.playerType = type;

            int column = i % gridColumns;
            int row = i / gridColumns;
            float offsetX = (gridColumns - 1) * spacing * 0.5f;
            float offsetZ = (rowCount - 1) * spacing * 0.5f;

            playerObject.transform.localPosition = new Vector3(
                (column * spacing) - offsetX,
                0f,
                (row * spacing) - offsetZ
            );
            playerObject.transform.localRotation = Quaternion.identity;

            players.Add(player);
        }
    }

    public int hordeSize = 10;

    public int TotalDamage()
    {
        int damage = 0;

        foreach (Player player in players)
        {
            if (player != null && player.playerType != null)
            {
                damage += player.playerType.damage;
            }
        }

        return damage;
    }
}