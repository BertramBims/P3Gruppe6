using UnityEngine;

public enum BattlePhase
{
    Fighting,   // the player is focused: everyone fights
    PushedBack, // the player is distracted: the crabs charge and the ducks can't hit back
    Paused      // break or end screen: everyone is frozen
}

/// <summary>
/// One shared answer to "what is the battle doing right now?".
/// CombatManager sets it; HordeUnit, UnitAttacker, DuckPushback and the UI read it.
/// Because units check it themselves, reinforcements that spawn mid-pause freeze too.
/// </summary>
public static class BattleState
{
    public static BattlePhase Phase { get; private set; }

    public static bool IsFighting => Phase == BattlePhase.Fighting;
    public static bool IsPushedBack => Phase == BattlePhase.PushedBack;
    public static bool IsPaused => Phase == BattlePhase.Paused;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Phase = BattlePhase.Fighting;
    }

    public static void SetPhase(BattlePhase phase)
    {
        Phase = phase;
    }
}
