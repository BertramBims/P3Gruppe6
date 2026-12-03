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

    void Awake()
    {
        BuildHorde();
        SpawnHero();
    }

    // In Start, because the army manager loads the duck levels in its Awake.
    private void Start()
    {
        ConfigureAttackers();

        if (DuckArmyManager.Instance != null)
        {
            DuckArmyManager.Instance.OnLevelUp += HandleLevelUp;
        }
    }

    private void OnDestroy()
    {
        if (DuckArmyManager.Instance != null)
        {
            DuckArmyManager.Instance.OnLevelUp -= HandleLevelUp;
        }
    }

    private void HandleLevelUp(DuckSoldierInstance soldier, int newLevel)
    {
        ConfigureAttackers();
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

    /// <summary>
    /// Gives every duck its own per-hit damage: its PlayerType damage times the hero and level multipliers.
    /// Call this again if the hero or the duck types change mid-battle.
    /// </summary>
    public void ConfigureAttackers()
    {
        float multiplier = GetHeroMultiplier();

        foreach (Player player in players)
        {
            if (player == null || player.playerType == null)
            {
                continue;
            }

            if (player.TryGetComponent(out UnitAttacker attacker))
            {
                attacker.SetDamage(player.playerType.damage * multiplier * GetLevelMultiplier(player));
            }
        }
    }

    private static float GetLevelMultiplier(Player player)
    {
        if (player.soldierType == null || DuckArmyManager.Instance == null)
        {
            return 1f;
        }

        DuckSoldierInstance soldier = DuckArmyManager.Instance.GetSoldier(player.soldierType);
        return soldier != null ? player.soldierType.DamageMultiplierAtLevel(soldier.level) : 1f;
    }

    private float GetHeroMultiplier()
    {
        return hero != null && hero.heroType != null ? hero.heroType.damageMultiplier : 1f;
    }
}
