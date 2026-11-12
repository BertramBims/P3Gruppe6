using UnityEngine;

/// <summary>
/// One shared switch for "is the battle paused right now?".
/// CombatManager sets it; HordeUnit and UnitAttacker read it.
/// Because units check it themselves, reinforcements that spawn mid-pause freeze too.
/// </summary>
public static class BattleState
{
    public static bool IsPaused { get; private set; }

    public static event System.Action<bool> PausedChanged; // for UI: "Focus to keep fighting!"

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        IsPaused = false;
        PausedChanged = null;
    }

    public static void SetPaused(bool isPaused)
    {
        if (IsPaused == isPaused)
        {
            return;
        }

        IsPaused = isPaused;
        PausedChanged?.Invoke(isPaused);
    }
}