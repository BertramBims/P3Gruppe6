using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Spawns the crab hordes of a level, one after the other. CombatManager asks for the next one.
/// A horde can be bigger than what fits on the beach at once: the rest come as reinforcements.
/// Crabs are never destroyed. A dead one is disabled and used again for the next crab of its kind.
/// </summary>
public class EnemyHorde : MonoBehaviour
{
    private const int MaxActiveCrabs = 25;

    // The spawn points float above the terrain, so the search for the ground has to reach far.
    private const float GroundSearchDistance = 30f;

    [Header("Hordes")]
    [Tooltip("In the battle scene the LevelManager replaces this with the level from the menu.")]
    [SerializeField] private LevelType level;

    [Tooltip("Only used in test scenes without a Level.")]
    [SerializeField] private GameObject crabCapsulePrefab;

    [Tooltip("Only used in test scenes without a Level.")]
    [SerializeField, Min(1)] private int hordeSize = 25;

    [Header("Formation")]
    [SerializeField, Min(1)] private int gridColumns = 5;
    [SerializeField, Min(0f)] private float spacing = 1.5f;

    [Header("Reinforcements")]
    [Tooltip("Seconds before a dead crab is replaced, if the horde has more than 25 crabs.")]
    [SerializeField, Min(0f)] private float reinforcementDelay = 1.5f;

    [Tooltip("Used in order: 1, 2, 3 ... then back to 1. Every new horde appears at the next point, and so does every reinforcement. Empty = around this object.")]
    [SerializeField] private Transform[] spawnPoints;

    [Tooltip("Random spread around a spawn point, so reinforcements that land on the same point don't stack.")]
    [SerializeField, Min(0f)] private float spawnScatterRadius = 1.5f;

    [Header("Rewards")]
    [Tooltip("Found automatically if left empty.")]
    [SerializeField] private SessionRewards sessionRewards;

    private readonly Dictionary<UnitHealth, Crab> crabs = new Dictionary<UnitHealth, Crab>();
    private readonly Dictionary<GameObject, Stack<Crab>> freeCrabs = new Dictionary<GameObject, Stack<Crab>>();
    private readonly List<GameObject> lineup = new List<GameObject>(MaxActiveCrabs);
    private readonly Queue<GameObject> reinforcements = new Queue<GameObject>();

    private int totalCrabs;
    private int deathCount;
    private int nextSpawnPointIndex;
    private float strength = 1f;

    public event System.Action Spawned;
    public event System.Action Defeated;
    public event System.Action<int> BossDefeated; // the XP it gave

    /// <summary>1 for the first horde of the session.</summary>
    public int HordeNumber { get; private set; }

    /// <summary>0 = the boss is in this horde. -1 = there is no boss in this level.</summary>
    public int HordesUntilBoss { get; private set; } = -1;

    /// <summary>Null when there is no boss on the beach.</summary>
    public UnitHealth Boss { get; private set; }

    public int RemainingCrabs => totalCrabs - deathCount;

    private void Awake()
    {
        if (sessionRewards == null)
        {
            // Done once at startup, instead of on every death.
            sessionRewards = FindFirstObjectByType<SessionRewards>();
        }

        // The first horde starts at this object, the next ones at the spawn points.
        SpawnHorde(transform);
    }

    private void OnDestroy()
    {
        foreach (UnitHealth health in crabs.Keys)
        {
            if (health != null)
            {
                health.Died -= HandleCrabDied;
            }
        }
    }

    /// <summary>Must be called before this object's Awake, because that is where the first horde spawns.</summary>
    public void SetLevel(LevelType newLevel)
    {
        level = newLevel;
    }

    public void SetSpawnPoints(Transform[] newSpawnPoints)
    {
        spawnPoints = newSpawnPoints;
    }

    public bool IsDefeated()
    {
        return deathCount >= totalCrabs;
    }

    public void SpawnNextHorde()
    {
        SpawnHorde(GetNextSpawnPoint());
    }

    private void SpawnHorde(Transform origin)
    {
        StopAllCoroutines();
        HordeNumber++;
        deathCount = 0;
        Boss = null;

        RemoveLivingCrabs();
        FillLineup();
        totalCrabs = lineup.Count;
        reinforcements.Clear();

        int firstWave = Mathf.Min(MaxActiveCrabs, lineup.Count);
        List<Vector3> places = GetFormation(firstWave);

        for (int i = 0; i < lineup.Count; i++)
        {
            if (i < firstWave)
            {
                SpawnCrab(lineup[i], origin.TransformPoint(places[i]));
            }
            else
            {
                reinforcements.Enqueue(lineup[i]);
            }
        }

        Spawned?.Invoke();
    }

    // Normally there are none, because the next horde only comes when this one is beaten.
    private void RemoveLivingCrabs()
    {
        foreach (Crab crab in crabs.Values)
        {
            if (crab.GameObject.activeSelf)
            {
                crab.GameObject.SetActive(false);
                PutBack(crab);
            }
        }
    }

    /// <summary>One prefab for every crab in the current horde.</summary>
    private void FillLineup()
    {
        lineup.Clear();

        if (level == null)
        {
            AddToLineup(crabCapsulePrefab, hordeSize);
            return;
        }

        strength = level.GetStrength(HordeNumber);
        HordesUntilBoss = level.GetHordesUntilBoss(HordeNumber);

        foreach (LevelType.CrabGroup group in level.GetHorde(HordeNumber).Groups)
        {
            AddToLineup(group.prefab, group.count);
        }
    }

    private void AddToLineup(GameObject prefab, int count)
    {
        if (prefab == null)
        {
            Debug.LogWarning("EnemyHorde: A crab group has no prefab.", this);
            return;
        }

        for (int i = 0; i < count; i++)
        {
            lineup.Add(prefab);
        }
    }

    // Grid places around the origin, the ones in the middle first.
    private List<Vector3> GetFormation(int count)
    {
        List<Vector3> places = new List<Vector3>(count);
        int rowCount = Mathf.CeilToInt(count / (float)gridColumns);
        float offsetX = (gridColumns - 1) * spacing * 0.5f;
        float offsetZ = (rowCount - 1) * spacing * 0.5f;

        for (int i = 0; i < count; i++)
        {
            int column = i % gridColumns;
            int row = i / gridColumns;
            places.Add(new Vector3((column * spacing) - offsetX, 0f, (row * spacing) - offsetZ));
        }

        places.Sort((a, b) => a.sqrMagnitude.CompareTo(b.sqrMagnitude));
        return places;
    }

    private void SpawnCrab(GameObject prefab, Vector3 position)
    {
        if (NavMesh.SamplePosition(position, out NavMeshHit hit, GroundSearchDistance, NavMesh.AllAreas))
        {
            position = hit.position;
        }

        Crab crab = TakeCrab(prefab, position);

        if (crab.Type != null)
        {
            crab.Health.SetMaxHealth(Mathf.RoundToInt(crab.Type.health * strength));
        }
        else
        {
            crab.Health.ResetHealth();
        }

        // Moved while it's still disabled, so the NavMeshAgent wakes up in the right place.
        crab.GameObject.transform.position = position;
        crab.GameObject.SetActive(true);

        if (crab.IsBoss)
        {
            Boss = crab.Health;
        }
    }

    /// <summary>Uses a dead crab of the same kind again, or makes a new one.</summary>
    private Crab TakeCrab(GameObject prefab, Vector3 position)
    {
        if (freeCrabs.TryGetValue(prefab, out Stack<Crab> free) && free.Count > 0)
        {
            return free.Pop();
        }

        GameObject crabObject = Instantiate(prefab, position, transform.rotation, transform);
        Crab crab = new Crab(prefab, crabObject);

        if (crab.Type == null)
        {
            Debug.LogWarning($"EnemyHorde: {crabObject.name} has no EnemyType. Using UnitHealth's default.", crabObject);
        }

        crab.Health.Died += HandleCrabDied;
        crabs.Add(crab.Health, crab);
        return crab;
    }

    private void HandleCrabDied(UnitHealth health)
    {
        Crab crab = crabs[health];

        deathCount++;
        int xp = GiveRewards(crab.Type);

        // Disabling it removes it from UnitRegistry, so the ducks retarget instantly.
        crab.GameObject.SetActive(false);
        PutBack(crab);

        if (crab.IsBoss)
        {
            Boss = null;
            BossDefeated?.Invoke(xp);
        }

        if (IsDefeated())
        {
            Defeated?.Invoke();
        }
        else if (reinforcements.Count > 0)
        {
            StartCoroutine(ReinforceAfterDelay(reinforcements.Dequeue()));
        }
    }

    private void PutBack(Crab crab)
    {
        if (!freeCrabs.TryGetValue(crab.Prefab, out Stack<Crab> free))
        {
            free = new Stack<Crab>();
            freeCrabs.Add(crab.Prefab, free);
        }

        free.Push(crab);
    }

    private IEnumerator ReinforceAfterDelay(GameObject prefab)
    {
        yield return new WaitForSeconds(reinforcementDelay);

        Vector2 scatter = Random.insideUnitCircle * spawnScatterRadius;
        SpawnCrab(prefab, GetNextSpawnPoint().position + new Vector3(scatter.x, 0f, scatter.y));
    }

    private Transform GetNextSpawnPoint()
    {
        // Try each point at most once, skipping empty slots in the array.
        for (int attempt = 0; attempt < spawnPoints.Length; attempt++)
        {
            Transform candidate = spawnPoints[nextSpawnPointIndex];

            // % wraps the index back to 0 after the last point: 0, 1, 2, 0, 1, 2 ...
            nextSpawnPointIndex = (nextSpawnPointIndex + 1) % spawnPoints.Length;

            if (candidate != null)
            {
                return candidate;
            }
        }

        return transform;
    }

    /// <summary>Returns the XP that was given.</summary>
    private int GiveRewards(EnemyType enemyType)
    {
        if (enemyType == null)
        {
            return 0;
        }

        if (Random.Range(0f, 100f) < enemyType.lootDropChance)
        {
            Debug.Log("Loot dropped!");
        }

        int xp = Mathf.RoundToInt(enemyType.xp * strength);
        return sessionRewards != null ? sessionRewards.AddXP(xp) : 0;
    }

    // Draws the spawn points and their order in the Scene view when the horde is selected.
    private void OnDrawGizmosSelected()
    {
        if (spawnPoints == null)
        {
            return;
        }

        Gizmos.color = new Color(1f, 0.4f, 0.2f);
        Transform previous = null;

        foreach (Transform point in spawnPoints)
        {
            if (point == null)
            {
                continue;
            }

            Gizmos.DrawWireSphere(point.position, Mathf.Max(spawnScatterRadius, 0.25f));

            if (previous != null)
            {
                Gizmos.DrawLine(previous.position, point.position);
            }

            previous = point;
        }
    }

    /// <summary>
    /// Everything the horde needs to know about one crab, cached once when it's made.
    /// </summary>
    private sealed class Crab
    {
        public Crab(GameObject prefab, GameObject gameObject)
        {
            Prefab = prefab;
            GameObject = gameObject;
            Type = gameObject.TryGetComponent(out Enemy enemy) ? enemy.enemyType : null;
            Health = gameObject.TryGetComponent(out UnitHealth health) ? health : gameObject.AddComponent<UnitHealth>();
            IsBoss = gameObject.TryGetComponent(out BossCrab _);
        }

        public GameObject Prefab { get; }
        public GameObject GameObject { get; }
        public EnemyType Type { get; }
        public UnitHealth Health { get; }
        public bool IsBoss { get; }
    }
}
