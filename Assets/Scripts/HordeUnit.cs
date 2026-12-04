using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Moves one duck or crab toward the nearest active opponent using a NavMeshAgent.
/// Put this on the ROOT of the Player / CrabCapsule prefab.
/// The root only turns left/right (yaw). Slope tilting is done on the model child
/// by TerrainAligner, so the agent's own rotation never gets messed up.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class HordeUnit : MonoBehaviour
{
    [Header("Team")]
    [SerializeField] private Team team;

    [Header("Targeting")]
    [Tooltip("Seconds between nearest-enemy searches. Lower = more responsive, higher = cheaper.")]
    [SerializeField, Min(0.05f)] private float retargetInterval = 0.25f;

    [Header("Movement")]
    [Tooltip("Distance at which the unit stops walking and counts as 'in combat'.")]
    [SerializeField, Min(0f)] private float attackRange = 1.2f;

    [Tooltip("Crabs run this many times faster while the player is distracted.")]
    [SerializeField, Min(1f)] private float chargeMultiplier = 2.5f;

    [Tooltip("A charging crab stops running this close to its target, in metres.")]
    [SerializeField, Min(0f)] private float chargeStopDistance = 12f;

    [Tooltip("How fast the unit turns, in degrees per second.")]
    [SerializeField, Min(0f)] private float turnSpeed = 540f;

    [Tooltip("Below this speed the unit faces its target instead of its movement direction.")]
    [SerializeField, Min(0f)] private float facingSpeedThreshold = 0.1f;

    [Tooltip("How far to search for the NavMesh when the unit spawns or is placed.")]
    [SerializeField, Min(0.1f)] private float spawnSnapDistance = 3f;

    [Header("Crowding")]
    [Tooltip("Random avoidance priority range. Mixed priorities stop units from shoving each other in a stalemate.")]
    [SerializeField] private Vector2Int avoidancePriorityRange = new Vector2Int(40, 60);

    private NavMeshAgent agent;
    private HordeUnit target;
    private float retargetTimer;
    private float baseSpeed;
    private float speedMultiplier = 1f;
    private Vector3 holdPosition;
    private bool isHolding;

    // Fully qualified because "using System;" would make Random ambiguous.
    public event System.Action<HordeUnit> TargetChanged;

    public Team Team => team;
    public HordeUnit Target => target;
    public bool HasTarget => IsTargetValid();
    public bool IsInRange => IsTargetValid() && IsWithinAttackRange();
    public float DistanceToTarget => IsTargetValid() ? GetFlatOffsetToTarget().magnitude : float.PositiveInfinity;
    public float CurrentSpeed => agent != null ? agent.velocity.magnitude : 0f;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();

        // We rotate the unit ourselves (yaw only) so it never tips over.
        agent.updateRotation = false;
        agent.stoppingDistance = attackRange;
        baseSpeed = agent.speed;
        agent.avoidancePriority = Random.Range(avoidancePriorityRange.x, avoidancePriorityRange.y + 1);
    }

    private void OnEnable()
    {
        UnitRegistry.Register(this);

        // Target is null after OnDisable, so a freshly (re-)enabled unit
        // picks the nearest enemy on its very first Update.
        // This random timer only staggers the regular re-checks after that.
        retargetTimer = Random.Range(0f, retargetInterval);
    }

    private void OnDisable()
    {
        UnitRegistry.Unregister(this);
        SetTarget(null);
    }

    private void Start()
    {
        // The horde moves each unit to its grid slot AFTER Instantiate, so the agent
        // was created at the horde's origin. Warp puts it onto the NavMesh at its real spot.
        PlaceAt(transform.position);
    }

    private void Update()
    {
        if (!agent.isOnNavMesh)
        {
            return;
        }

        UpdateHold();

        if (BattleState.IsPaused)
        {
            Freeze();
            return;
        }

        if (isHolding || (BattleState.IsPushedBack && IsInRange))
        {
            // The ducks stand their ground but still face the crabs.
            // A crab that has reached a duck stops, and follows when the duck is driven back.
            Freeze();
        }
        else if (agent.isStopped)
        {
            agent.isStopped = false;
        }

        UpdateSpeed();

        retargetTimer -= Time.deltaTime;

        if (retargetTimer <= 0f)
        {
            // Regular check: maybe a closer enemy has shown up.
            retargetTimer = retargetInterval;
            Retarget();
        }
        else if (!IsTargetValid())
        {
            // Target was just disabled (or we never had one): find a new one right now,
            // but leave the timer alone so the units stay out of sync with each other.
            Retarget();
        }

        RotateTowardsFacing();
    }

    /// <summary>
    /// Teleports the unit onto the NavMesh near a position. Call it AFTER the object is active,
    /// because Warp only works on an enabled agent.
    /// </summary>
    public void PlaceAt(Vector3 position)
    {
        if (NavMesh.SamplePosition(position, out NavMeshHit hit, spawnSnapDistance, NavMesh.AllAreas))
        {
            agent.Warp(hit.position);
        }
        else
        {
            transform.position = position;
            Debug.LogWarning($"{name}: Couldn't find the NavMesh within {spawnSnapDistance} units. Is the terrain baked?", this);
        }
    }

    /// <summary>1.1 = walks 10% faster than the speed set on the NavMeshAgent.</summary>
    public void SetSpeedMultiplier(float value)
    {
        speedMultiplier = value;
    }

    /// <summary>Moves a duck that is holding its position, without leaving the NavMesh.</summary>
    public void Push(Vector3 offset)
    {
        if (isHolding && agent.isOnNavMesh)
        {
            agent.Move(offset);
            holdPosition = agent.nextPosition;
        }
    }

    // Agents shove each other when they overlap, so a whole crab horde would slide the ducks away.
    // Putting the duck back every frame means that only Push can move it.
    private void UpdateHold()
    {
        bool wasHolding = isHolding;
        isHolding = team == Team.Ducks && BattleState.IsPushedBack;

        if (!isHolding)
        {
            return;
        }

        if (!wasHolding)
        {
            holdPosition = agent.nextPosition;
        }

        agent.nextPosition = holdPosition;
    }

    private void UpdateSpeed()
    {
        bool isCharging = team == Team.Crabs && BattleState.IsPushedBack && DistanceToTarget > chargeStopDistance;
        agent.speed = baseSpeed * speedMultiplier * (isCharging ? chargeMultiplier : 1f);
    }

    private void Freeze()
    {
        if (agent.isStopped)
        {
            return;
        }

        // isStopped keeps the path, so the unit carries on where it left off when the pause ends.
        // Zeroing velocity stops it from sliding to a halt.
        agent.isStopped = true;
        agent.velocity = Vector3.zero;
    }

    private void Retarget()
    {
        SetTarget(UnitRegistry.FindNearestEnemy(this));

        if (target == null)
        {
            // Nobody left to fight.
            if (agent.hasPath)
            {
                agent.ResetPath();
            }

            return;
        }

        // Only refreshed on retarget, not every frame: path requests aren't free,
        // and a target that has moved a quarter of a second's worth is still close enough.
        agent.SetDestination(target.transform.position);
    }

    private void SetTarget(HordeUnit newTarget)
    {
        if (newTarget == target)
        {
            return;
        }

        target = newTarget;
        OnTargetChanged();
    }

    private void OnTargetChanged()
    {
        TargetChanged?.Invoke(target);
    }

    private void RotateTowardsFacing()
    {
        Vector3 lookDirection;

        if (agent.velocity.sqrMagnitude > facingSpeedThreshold * facingSpeedThreshold)
        {
            lookDirection = agent.velocity;
        }
        else if (IsTargetValid())
        {
            lookDirection = target.transform.position - transform.position;
        }
        else
        {
            return;
        }

        // Flatten to the ground plane: the root only ever turns around the Y axis.
        lookDirection.y = 0f;

        if (lookDirection.sqrMagnitude < 0.0001f)
        {
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(lookDirection, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
    }

    private bool IsTargetValid()
    {
        // Unity's == null check also catches destroyed objects.
        return target != null && target.isActiveAndEnabled;
    }

    private bool IsWithinAttackRange()
    {
        // Small buffer, because avoidance often parks agents just outside stoppingDistance.
        // The radius doesn't include the prefab's scale, which matters for big crabs like the boss.
        float range = attackRange + (agent.radius * transform.lossyScale.x);
        return GetFlatOffsetToTarget().sqrMagnitude <= range * range;
    }

    private Vector3 GetFlatOffsetToTarget()
    {
        Vector3 offset = target.transform.position - transform.position;
        offset.y = 0f;
        return offset;
    }
}