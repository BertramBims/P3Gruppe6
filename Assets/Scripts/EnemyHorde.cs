using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Spawns a pool of crabs that stands in for a bigger horde.
/// Every crab has its own UnitHealth. When one dies it's disabled, and if the horde
/// still has crabs in reserve, it comes back as a reinforcement after a short delay.
/// HordeUnit makes the returning crab pick the nearest duck automatically.
/// </summary>
public class EnemyHorde : MonoBehaviour
{
    private const int MaxPoolSize = 25;

    [Header("Spawning")]
    [SerializeField] private GameObject crabCapsulePrefab;
    [SerializeField, Min(1)] private int gridColumns = 5;
    [SerializeField, Min(0f)] private float spacing = 1.5f;
    [Tooltip("Total crabs in the horde. Only MaxPoolSize of them exist at once.")]
    [SerializeField, Min(1)] private int hordeSize = 100;

    [Header("Reinforcements")]
    [Tooltip("Seconds before a dead crab comes back as a reinforcement.")]
    [SerializeField, Min(0f)] private float reinforcementDelay = 1.5f;

    [Tooltip("Optional. Where reinforcements appear, keeping their grid formation. Empty = the crab's original slot.")]
    [SerializeField] private Transform reinforcementPoint;

    [Header("Rewards")]
    [Tooltip("Found automatically if left empty.")]
    [SerializeField] private SessionRewards sessionRewards;

    private readonly List<CrabSlot> crabs = new List<CrabSlot>(MaxPoolSize);

    private int deathCount;
    private int spawnedCount;

    public event System.Action Defeated;

    public int HordeSize => hordeSize;
    public int RemainingCrabs => hordeSize - deathCount;

    private void Awake()
    {
        if (sessionRewards == null)
        {
            // Done once at startup, instead of GameObject.Find("Canvas") on every death.
            sessionRewards = FindFirstObjectByType<SessionRewards>();
        }

        BuildHorde();
        deathCount = 0;
        spawnedCount = crabs.Count;
    }

    private void OnDestroy()
    {
        foreach (CrabSlot slot in crabs)
        {
            if (slot.Health != null)
            {
                slot.Health.Died -= HandleCrabDied;
            }
        }
    }

    public bool IsDefeated()
    {
        return deathCount >= hordeSize;
    }

    /// <summary>
    /// Legacy entry point for anything that still damages "the horde" as a whole
    /// (e.g. a hero ability). Hits the first living crab.
    /// </summary>
    public void TakeDamage(int damage)
    {
        foreach (CrabSlot slot in crabs)
        {
            if (slot.GameObject.activeInHierarchy && slot.Health.IsAlive)
            {
                slot.Health.TakeDamage(damage);
                return;
            }
        }
    }

    public void Respawn()
    {
        StopAllCoroutines();
        deathCount = 0;
        spawnedCount = crabs.Count;

        foreach (CrabSlot slot in crabs)
        {
            Vector3 position = transform.TransformPoint(slot.LocalSlot);
            ActivateAt(slot, position);
        }

        Debug.Log("Enemy Horde respawned!");
    }

    private void BuildHorde()
    {
        crabs.Clear();

        if (crabCapsulePrefab == null)
        {
            Debug.LogWarning("EnemyHorde: No CrabCapsule prefab assigned.", this);
            return;
        }

        int poolSize = Mathf.Min(MaxPoolSize, hordeSize);
        int rowCount = Mathf.CeilToInt(poolSize / (float)gridColumns);
        float offsetX = (gridColumns - 1) * spacing * 0.5f;
        float offsetZ = (rowCount - 1) * spacing * 0.5f;

        for (int i = 0; i < poolSize; i++)
        {
            GameObject crabObject = Instantiate(crabCapsulePrefab, transform);

            int column = i % gridColumns;
            int row = i / gridColumns;
            Vector3 localSlot = new Vector3((column * spacing) - offsetX, 0f, (row * spacing) - offsetZ);
            crabObject.transform.SetLocalPositionAndRotation(localSlot, Quaternion.identity);

            CrabSlot slot = new CrabSlot(
                crabObject,
                GetOrAddComponent<Enemy>(crabObject),
                GetOrAddComponent<UnitHealth>(crabObject),
                crabObject.GetComponent<HordeUnit>(),
                localSlot);

            EnemyType enemyType = slot.Enemy.enemyType;

            if (enemyType != null)
            {
                slot.Health.SetMaxHealth(enemyType.health);
            }
            else
            {
                Debug.LogWarning($"EnemyHorde: {crabObject.name} has no EnemyType. Using UnitHealth's default.", crabObject);
            }

            slot.Health.Died += HandleCrabDied;
            crabs.Add(slot);
        }
    }

    private void HandleCrabDied(UnitHealth health)
    {
        CrabSlot slot = FindSlot(health);

        if (slot == null)
        {
            return;
        }

        deathCount++;
        GiveRewards(slot.Enemy.enemyType);

        // Disabling it removes it from UnitRegistry, so the ducks retarget instantly.
        slot.GameObject.SetActive(false);

        if (IsDefeated())
        {
            OnDefeated();
            return;
        }

        if (spawnedCount < hordeSize)
        {
            spawnedCount++;
            StartCoroutine(ReinforceAfterDelay(slot));
        }
    }

    private IEnumerator ReinforceAfterDelay(CrabSlot slot)
    {
        yield return new WaitForSeconds(reinforcementDelay);

        Transform origin = reinforcementPoint != null ? reinforcementPoint : transform;
        ActivateAt(slot, origin.TransformPoint(slot.LocalSlot));
    }

    private void ActivateAt(CrabSlot slot, Vector3 position)
    {
        slot.Health.ResetHealth();

        // Move it while it's still disabled, so the NavMeshAgent wakes up in the right place...
        slot.GameObject.transform.position = position;
        slot.GameObject.SetActive(true);

        // ...then snap it onto the NavMesh. Its target is null, so it finds the nearest duck next frame.
        if (slot.Unit != null)
        {
            slot.Unit.PlaceAt(position);
        }
    }

    private void GiveRewards(EnemyType enemyType)
    {
        if (enemyType == null)
        {
            return;
        }

        if (sessionRewards != null)
        {
            sessionRewards.AddXP(enemyType.xp);
        }

        if (Random.Range(0f, 100f) < enemyType.lootDropChance)
        {
            Debug.Log("Loot dropped!");
        }
    }

    private CrabSlot FindSlot(UnitHealth health)
    {
        // Only 25 entries, and only on death, so a simple loop is fine.
        foreach (CrabSlot slot in crabs)
        {
            if (slot.Health == health)
            {
                return slot;
            }
        }

        return null;
    }

    private void OnDefeated()
    {
        Debug.Log("Enemy Horde defeated!");
        Defeated?.Invoke();
    }

    private static T GetOrAddComponent<T>(GameObject target) where T : Component
    {
        return target.TryGetComponent(out T component) ? component : target.AddComponent<T>();
    }

    /// <summary>
    /// Everything the horde needs to know about one pooled crab, cached once at spawn.
    /// </summary>
    private sealed class CrabSlot
    {
        public CrabSlot(GameObject gameObject, Enemy enemy, UnitHealth health, HordeUnit unit, Vector3 localSlot)
        {
            GameObject = gameObject;
            Enemy = enemy;
            Health = health;
            Unit = unit;
            LocalSlot = localSlot;
        }

        public GameObject GameObject { get; }
        public Enemy Enemy { get; }
        public UnitHealth Health { get; }
        public HordeUnit Unit { get; }
        public Vector3 LocalSlot { get; }
    }
}