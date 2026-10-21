using System.Collections.Generic;
using UnityEngine;

public class PlayerHorde : MonoBehaviour
{
    private const int MaxPoolSize = 25;

    [SerializeField] private GameObject heroPrefab;
    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private int gridColumns = 5;
    [SerializeField] private float spacing = 1.5f;
    [SerializeField] private Vector3 heroSpawnOffset = new Vector3(0f, 0f, 3f);
    public int hordeSize = 10;

    private List<Player> players = new List<Player>(MaxPoolSize);
    private PlayerHero hero;
    private float effectivedamage;

    void Awake()
    {
        BuildHorde();
        SpawnHero();
    }

    private void BuildHorde()
    {
        players.Clear();

        if (playerPrefab == null)
        {
            Debug.LogWarning("PlayerHorde: No player prefab assigned.");
            return;
        }

        int poolSize = Mathf.Min(MaxPoolSize, hordeSize);
        int rowCount = Mathf.CeilToInt(poolSize / (float)gridColumns);

        for (int i = 0; i < poolSize; i++)
        {
            GameObject playerObject = Instantiate(playerPrefab, transform);
            Player player = playerObject.GetComponent<Player>();

            if (player == null)
            {
                player = playerObject.AddComponent<Player>();
            }

            if (player.playerType == null)
            {
                Player prefabPlayer = playerPrefab.GetComponent<Player>();
                if (prefabPlayer != null && prefabPlayer.playerType != null)
                {
                    player.playerType = prefabPlayer.playerType;
                }
            }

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

    private void SpawnHero()
    {
        if (heroPrefab == null)
        {
            Debug.LogWarning("PlayerHorde: No hero prefab assigned.");
            return;
        }

        GameObject heroObject = Instantiate(heroPrefab, transform);
        hero = heroObject.GetComponent<PlayerHero>();

        if (hero == null)
        {
            hero = heroObject.AddComponent<PlayerHero>();
        }

        PlayerHero prefabHeroPlayer = heroPrefab.GetComponent<PlayerHero>();
        if (prefabHeroPlayer != null && prefabHeroPlayer.heroType != null)
        {
            hero.heroType = prefabHeroPlayer.heroType;
        }

        heroObject.transform.localPosition = heroSpawnOffset;
        heroObject.transform.localRotation = Quaternion.identity;
    }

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

        if (hero != null && hero.heroType != null)
        {
            damage = Mathf.RoundToInt(damage * hero.heroType.damageMultiplier);
        }

        return damage;
    }
}