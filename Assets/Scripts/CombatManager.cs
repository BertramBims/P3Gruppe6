using System.Collections;
using UnityEngine;

/// <summary>
/// Runs the battle: a countdown that only ticks while the player is focused,
/// a pause while they're distracted, and a fresh crab horde when one is beaten.
/// It no longer deals damage itself; the ducks do that through UnitAttacker.
/// </summary>
public class CombatManager : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Found automatically if left empty.")]
    [SerializeField] private EnemyHorde enemyHorde;
    [SerializeField] private ProcrastinationMonitor procrastinationMonitor;

    [Header("Combat")]
    [Tooltip("Seconds of FOCUSED time the battle lasts. Distracted time doesn't count.")]
    [SerializeField, Min(1f)] public float combatDuration = 60f;

    [Tooltip("Seconds between the horde being beaten and a new one appearing.")]
    [SerializeField, Min(0f)] private float respawnDelay = 2f;

    [Header("Focus")]
    [Tooltip("The battle pauses when DistractionScore goes ABOVE this.")]
    [SerializeField, Range(0f, 1f)] private float distractedThreshold = 0.35f;

    [Tooltip("The battle resumes when DistractionScore drops BELOW this. Keep it a little under the distracted threshold.")]
    [SerializeField, Range(0f, 1f)] private float focusedThreshold = 0.3f;

    private float remainingTime;
    private bool isRunning;
    private bool isDistracted;

    public event System.Action CombatFinished;

    public float RemainingTime => remainingTime;
    public bool IsRunning => isRunning;
    public bool IsDistracted => isDistracted;

    private void Awake()
    {
        if (enemyHorde == null)
        {
            enemyHorde = FindFirstObjectByType<EnemyHorde>();
        }

        if (procrastinationMonitor == null)
        {
            Debug.LogWarning("CombatManager: No ProcrastinationMonitor assigned. The battle will never pause.", this);
        }
    }

    private void OnEnable()
    {
        if (enemyHorde != null)
        {
            enemyHorde.Defeated += HandleHordeDefeated;
        }
    }

    private void OnDisable()
    {
        if (enemyHorde != null)
        {
            enemyHorde.Defeated -= HandleHordeDefeated;
        }
    }

    private void Start()
    {
        //StartCombat();
    }

    private void Update()
    {
        if (!isRunning)
        {
            return;
        }

        UpdateFocus();
        BattleState.SetPaused(isDistracted);

        // Same rule as the old loop: the clock only runs while the player is focused.
        if (isDistracted)
        {
            return;
        }

        remainingTime -= Time.deltaTime;

        if (remainingTime <= 0f)
        {
            FinishCombat();
        }
    }

    private void OnValidate()
    {
        // The resume threshold must not be above the pause threshold, or it would flicker.
        focusedThreshold = Mathf.Min(focusedThreshold, distractedThreshold);
    }

    public void StartCombat()
    {
        remainingTime = combatDuration;
        isDistracted = false;
        isRunning = true;
        BattleState.SetPaused(false);

        // A break can start just after a horde was beaten, which cancels the new one. Bring it now instead.
        if (enemyHorde != null && enemyHorde.IsDefeated())
        {
            enemyHorde.Respawn();
        }
    }

    /// <summary>Stops the battle during a break without counting it as finished.</summary>
    public void PauseForBreak()
    {
        isRunning = false;
        isDistracted = false;
        StopAllCoroutines();
        BattleState.SetPaused(true);
    }

    private void UpdateFocus()
    {
        if (procrastinationMonitor == null)
        {
            isDistracted = false;
            return;
        }

        float score = procrastinationMonitor.DistractionScore;

        // Two thresholds instead of one: a score hovering around 0.35 would otherwise
        // pause and unpause the battle several times a second.
        isDistracted = isDistracted
            ? score > focusedThreshold
            : score > distractedThreshold;
    }

    private void FinishCombat()
    {
        remainingTime = 0f;
        isRunning = false;
        StopAllCoroutines();

        // Freeze everyone in place for the end screen.
        BattleState.SetPaused(true);

        Debug.Log("Combat finished!");
        CombatFinished?.Invoke();
    }

    private void HandleHordeDefeated()
    {
        if (isRunning)
        {
            StartCoroutine(RespawnHordeAfterDelay());
        }
    }

    private IEnumerator RespawnHordeAfterDelay()
    {
        yield return new WaitForSeconds(respawnDelay);

        if (isRunning)
        {
            enemyHorde.Respawn();
        }
    }
}
