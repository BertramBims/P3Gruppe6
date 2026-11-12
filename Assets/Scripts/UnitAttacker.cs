using UnityEngine;

/// <summary>
/// Hits the unit's current target on a fixed interval while it's in range.
/// Put it on the duck prefab root, next to HordeUnit. PlayerHorde sets the damage.
/// </summary>
[RequireComponent(typeof(HordeUnit))]
public class UnitAttacker : MonoBehaviour
{
    [Tooltip("Damage per hit. PlayerHorde overwrites this from the PlayerType and hero multiplier.")]
    [SerializeField, Min(0)] private int damage = 1;

    [Tooltip("Seconds between hits.")]
    [SerializeField, Min(0.05f)] private float attackInterval = 1f;

    private HordeUnit unit;
    private IDamageable targetDamageable;
    private float attackTimer;

    // Fully qualified because "using System;" would make Random ambiguous (System.Random vs UnityEngine.Random).
    public event System.Action Attacked; // hook animations, sounds and VFX onto this

    public int Damage => damage;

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
        // Paused: no attacks, and the cooldown is frozen too.
        if (BattleState.IsPaused)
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

        attackTimer = attackInterval;
        targetDamageable.TakeDamage(damage);
        OnAttacked();
    }

    public void SetDamage(int value)
    {
        damage = Mathf.Max(0, value);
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