using System.Collections.Generic;
using UnityEngine;

public class PlayerHorde : MonoBehaviour
{
    private const int MaxPoolSize = 25;

    [SerializeField] private GameObject heroPrefab;

    [Tooltip("Only used in test scenes without a DuckArmyManager. Otherwise the player's army decides.")]
    [SerializeField] private GameObject playerPrefab;

    [SerializeField] private int gridColumns = 5;
    [SerializeField] private float spacing = 1.5f;
    [SerializeField] private Vector3 heroSpawnOffset = new Vector3(0f, 0f, 3f);

    [Tooltip("Only used in test scenes without a DuckArmyManager. Otherwise the GameCatalog decides.")]
    public int hordeSize = 10;

    private List<Player> players = new List<Player>(MaxPoolSize);
    private PlayerHero hero;
    private float heroBaseDamage;

    void Awake()
    {
        BuildHorde();
        SpawnHero();
    }

    // In Start, because the army manager loads the duck levels in its Awake.
    private void Start()
    {
        if (hero != null && hero.TryGetComponent(out UnitAttacker heroAttacker))
        {
            heroBaseDamage = heroAttacker.Damage;
        }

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

        List<GameObject> prefabs = GetDuckPrefabs();
        int poolSize = Mathf.Min(MaxPoolSize, prefabs.Count);
        int rowCount = Mathf.CeilToInt(poolSize / (float)gridColumns);

        for (int i = 0; i < poolSize; i++)
        {
            GameObject playerObject = Instantiate(prefabs[i], transform);
            Player player = playerObject.GetComponent<Player>();

            if (player == null)
            {
                player = playerObject.AddComponent<Player>();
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

    /// <summary>One prefab for every duck in the army, so each type stands together as a group.</summary>
    private List<GameObject> GetDuckPrefabs()
    {
        List<GameObject> prefabs = new List<GameObject>(MaxPoolSize);

        if (DuckArmyManager.Instance == null)
        {
            AddPrefab(prefabs, playerPrefab, hordeSize);
            return prefabs;
        }

        PlayerProgress progress = DuckArmyManager.Instance.Progress;

        for (int slot = 0; slot < progress.Army.Count; slot++)
        {
            AddPrefab(prefabs, progress.Army[slot].battlePrefab, progress.GetArmyCount(slot));
        }

        return prefabs;
    }

    private static void AddPrefab(List<GameObject> prefabs, GameObject prefab, int count)
    {
        if (prefab == null)
        {
            Debug.LogWarning("PlayerHorde: A duck type has no battle prefab.");
            return;
        }

        for (int i = 0; i < count; i++)
        {
            prefabs.Add(prefab);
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
    /// Gives every duck its own per-hit damage: its PlayerType damage times the hero, level and hat multipliers.
    /// The hat also speeds up the whole army, hero included.
    /// Call this again if the hero, the hat or the duck types change mid-battle.
    /// </summary>
    public void ConfigureAttackers()
    {
        float hatDamage = GetHatMultiplier(HatBonus.Damage);
        float multiplier = GetHeroMultiplier() * hatDamage;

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

            ApplyHatSpeed(player);
        }

        if (hero != null)
        {
            if (hero.TryGetComponent(out UnitAttacker heroAttacker)) heroAttacker.SetDamage(heroBaseDamage * hatDamage);
            ApplyHatSpeed(hero);
        }
    }

    private static void ApplyHatSpeed(Component duck)
    {
        if (duck.TryGetComponent(out UnitAttacker attacker)) attacker.SetSpeedMultiplier(GetHatMultiplier(HatBonus.AttackSpeed));
        if (duck.TryGetComponent(out HordeUnit unit)) unit.SetSpeedMultiplier(GetHatMultiplier(HatBonus.MoveSpeed));
    }

    private static float GetHatMultiplier(HatBonus bonus)
    {
        return DuckArmyManager.Instance != null ? DuckArmyManager.Instance.Progress.GetHatMultiplier(bonus) : 1f;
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
