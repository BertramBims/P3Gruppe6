using UnityEngine;

/// <summary>
/// Counts focused time during a battle and puts it into the player's current unlock goal.
/// Uses the same "is the player distracted?" decision as the ducks. Put it next to CombatManager.
/// </summary>
[RequireComponent(typeof(CombatManager))]
public class FocusProgressTracker : MonoBehaviour
{
    [Tooltip("Seconds between saves, so quitting or crashing loses very little.")]
    [SerializeField, Min(1f)] private float saveInterval = 15f;

    private CombatManager combatManager;
    private float unsavedSeconds;

    private void Awake()
    {
        combatManager = GetComponent<CombatManager>();
    }

    private void Update()
    {
        if (!combatManager.IsRunning || combatManager.IsDistracted) return;

        unsavedSeconds += Time.deltaTime; // 0 while the game is paused

        if (unsavedSeconds >= saveInterval) Flush();
    }

    private void OnDisable()
    {
        Flush();
    }

    // Runs before objects are destroyed, so the army manager still exists.
    private void OnApplicationQuit()
    {
        Flush();
    }

    /// <summary>Adds the time counted so far to the goal right away.</summary>
    public void Flush()
    {
        if (unsavedSeconds <= 0f || DuckArmyManager.Instance == null) return;

        float seconds = unsavedSeconds;
        unsavedSeconds = 0f;
        DuckArmyManager.Instance.AddFocusedTime(seconds);
    }
}
