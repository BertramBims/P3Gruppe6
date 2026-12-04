using UnityEngine;

/// <summary>
/// Hits the unit's current target on a fixed interval while it's in range.
/// Put it on the duck prefab root, next to HordeUnit. PlayerHorde sets the damage.
/// </summary>
[RequireComponent(typeof(HordeUnit))]
public class UnitAttacker : MonoBehaviour
{
    [Tooltip("Average damage per hit. PlayerHorde overwrites this from the PlayerType and hero multiplier.")]
    [SerializeField, Min(0)] private float damage = 1f;

    [Tooltip("Seconds between hits.")]
    [SerializeField, Min(0.05f)] private float attackInterval = 1f;

    private HordeUnit unit;
    private IDamageable targetDamageable;
    private float attackTimer;
    private float damageCarry;
    private float speedMultiplier = 1f;

    // Fully qualified because "using System;" would make Random ambiguous (System.Random vs UnityEngine.Random).
    public event System.Action Attacked; // hook animations, sounds and VFX onto this

    public float Damage => damage;

    private void Awake()
    {
        unit = GetComponent<HordeUnit>();
    }

    private void OnEnable()
    {
        unit.TargetChanged += HandleTargetChanged;

        // Small random offset so 20 ducks don't all swing on the exact same frame.
        attackTimer = Random.Range(0f, attackInterval * 0.5f);
    }

    private void OnDisable()
    {
        unit.TargetChanged -= HandleTargetChanged;
        targetDamageable = null;
    }

    private void Update()
    {
        // Paused or pushed back: no attacks, and the cooldown is frozen too.
        if (!BattleState.IsFighting)
        {
            return;
        }

        if (attackTimer > 0f)
        {
            attackTimer -= Time.deltaTime;
        }

        if (attackTimer > 0f || !CanAttack())
        {
            return;
        }

        attackTimer = attackInterval / speedMultiplier;
        targetDamageable.TakeDamage(NextHitDamage());
        OnAttacked();
    }

    public void SetDamage(float value)
    {
        damage = Mathf.Max(0f, value);
    }

    /// <summary>1.1 = 10% more attacks per second.</summary>
    public void SetSpeedMultiplier(float value)
    {
        speedMultiplier = Mathf.Max(0.1f, value);
    }

    // Health is in whole numbers, so the fraction is saved up for the next hits:
    // 3.3 damage hits for 3, 3, 3, 4 ... Without this, small bonuses would be rounded away.
    private int NextHitDamage()
    {
        damageCarry += damage;
        int hit = Mathf.FloorToInt(damageCarry + 0.001f);
        damageCarry -= hit;
        return hit;
    }

    private bool CanAttack()
    {
        return unit.IsInRange && targetDamageable != null && targetDamageable.IsAlive;
    }

    private void HandleTargetChanged(HordeUnit newTarget)
    {
        // GetComponent runs once per target change, not every frame.
        targetDamageable = null;

        if (newTarget != null)
        {
            newTarget.TryGetComponent(out targetDamageable);
        }
    }

    private void OnAttacked()
    {
        Attacked?.Invoke();
    }
}
