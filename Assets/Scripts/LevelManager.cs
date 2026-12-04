using UnityEngine;

/// <summary>
/// Sets up the level the player picked in the menu, and marks it as beaten when its boss falls.
/// All levels use this one battle scene: only the environment and the hordes are swapped.
/// </summary>
[DefaultExecutionOrder(-90)] // after DuckArmyManager has loaded the save, before the hordes spawn
public class LevelManager : MonoBehaviour
{
    [Tooltip("The environment that is already in the scene. Used by levels without an environment prefab.")]
    [SerializeField] private GameObject sceneEnvironment;

    [SerializeField] private PlayerHorde playerHorde;
    [SerializeField] private EnemyHorde enemyHorde;

    private LevelType level;

    private void Awake()
    {
        if (DuckArmyManager.Instance == null)
        {
            return;
        }

        level = DuckArmyManager.Instance.Progress.SelectedLevel;

        if (level == null)
        {
            return;
        }

        enemyHorde.SetLevel(level);

        if (level.Environment != null)
        {
            LoadEnvironment(level.Environment);
        }
    }

    // In Start, so HordeView (which listens from OnEnable) has announced the beaten boss before a new level unlocks.
    private void Start()
    {
        enemyHorde.BossDefeated += HandleBossDefeated;
    }

    private void OnDestroy()
    {
        if (enemyHorde != null)
        {
            enemyHorde.BossDefeated -= HandleBossDefeated;
        }
    }

    private void LoadEnvironment(LevelEnvironment prefab)
    {
        // Off before the new one arrives, so there is never ground from two levels at once.
        sceneEnvironment.SetActive(false);

        LevelEnvironment environment = Instantiate(prefab);

        Place(playerHorde.transform, environment.PlayerStart);
        Place(enemyHorde.transform, environment.EnemyStart);
        enemyHorde.SetSpawnPoints(environment.SpawnPoints);
    }

    private static void Place(Transform horde, Transform start)
    {
        horde.SetPositionAndRotation(start.position, start.rotation);
    }

    private void HandleBossDefeated(int xp)
    {
        if (level != null && DuckArmyManager.Instance != null)
        {
            DuckArmyManager.Instance.BeatLevel(level);
        }
    }
}
