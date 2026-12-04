using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Keeps track of every active unit on each team, so units can find opponents
/// without calling Find or FindObjectsByType at runtime.
/// Units add themselves in OnEnable and remove themselves in OnDisable,
/// so a disabled crab disappears from the list automatically.
/// </summary>
/// 

public enum Team
{
    Ducks,
    Crabs
}

public static class UnitRegistry
{
    private static readonly List<HordeUnit> DuckUnits = new List<HordeUnit>(32);
    private static readonly List<HordeUnit> CrabUnits = new List<HordeUnit>(32);

    // Static lists survive between Play sessions if Domain Reload is turned off
    // (Project Settings > Editor > Enter Play Mode Settings). Clearing them here
    // stops "ghost" units from a previous session from being targeted.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        DuckUnits.Clear();
        CrabUnits.Clear();
    }

    public static void Register(HordeUnit unit)
    {
        List<HordeUnit> list = GetList(unit.Team);

        if (!list.Contains(unit))
        {
            list.Add(unit);
        }
    }

    public static void Unregister(HordeUnit unit)
    {
        GetList(unit.Team).Remove(unit);
    }

    public static int CountActive(Team team)
    {
        return GetList(team).Count;
    }

    /// <summary>
    /// Read-only view of a team's active units. Other scripts can loop over it but can't add or remove.
    /// Loop with a for-loop, not foreach: foreach on an interface allocates garbage every call.
    /// </summary>
    public static IReadOnlyList<HordeUnit> GetUnits(Team team)
    {
        return GetList(team);
    }

    /// <summary>The middle of a team. Returns zero if the team has no active units.</summary>
    public static Vector3 GetCentre(Team team)
    {
        List<HordeUnit> units = GetList(team);
        Vector3 sum = Vector3.zero;

        for (int i = 0; i < units.Count; i++)
        {
            sum += units[i].transform.position;
        }

        return units.Count > 0 ? sum / units.Count : Vector3.zero;
    }

    public static HordeUnit FindNearestEnemy(HordeUnit seeker)
    {
        List<HordeUnit> opponents = GetList(GetOpposingTeam(seeker.Team));
        Vector3 origin = seeker.transform.position;

        HordeUnit nearest = null;
        float nearestSqrDistance = float.MaxValue;

        // Plain for-loop instead of LINQ: this runs often and must not allocate.
        for (int i = 0; i < opponents.Count; i++)
        {
            HordeUnit candidate = opponents[i];
            float sqrDistance = (candidate.transform.position - origin).sqrMagnitude;

            if (sqrDistance < nearestSqrDistance)
            {
                nearestSqrDistance = sqrDistance;
                nearest = candidate;
            }
        }

        return nearest;
    }

    public static Team GetOpposingTeam(Team team)
    {
        return team == Team.Ducks ? Team.Crabs : Team.Ducks;
    }

    private static List<HordeUnit> GetList(Team team)
    {
        return team == Team.Ducks ? DuckUnits : CrabUnits;
    }
}