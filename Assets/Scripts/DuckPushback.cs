using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// What losing focus costs: once the crabs reach the ducks, they drive them back and knock
/// them over one by one. It can never lose the battle, because some ducks always stay on their feet.
/// When the player is focused again, the fallen ducks get up one by one.
/// A boss can also knock ducks over while the player is focused.
/// Put it on the PlayerHorde object. Only ducks with a DuckKnockout can fall, so the hero never does.
/// </summary>
public class DuckPushback : MonoBehaviour
{
    [Header("Pushing back")]
    [Tooltip("The ducks are only pushed back while a crab is this close to one of them, in metres.")]
    [SerializeField, Min(1f)] private float contactDistance = 9f;

    [Tooltip("How fast the ducks give ground, in metres per second.")]
    [SerializeField, Min(0f)] private float pushSpeed = 1.2f;

    [Tooltip("The most ground the ducks can lose in one distraction, in metres.")]
    [SerializeField, Min(0f)] private float maxPushDistance = 20f;

    [Header("Knocking out")]
    [Tooltip("Seconds of contact before the first duck falls. A quick glance away costs nothing.")]
    [SerializeField, Min(0f)] private float firstKnockoutDelay = 2f;

    [Tooltip("Seconds between the next ducks.")]
    [SerializeField, Min(0.1f)] private float knockoutInterval = 2.5f;

    [Tooltip("This part of the army never falls. The hero comes on top of that.")]
    [SerializeField, Range(0.1f, 1f)] private float alwaysStandingShare = 0.35f;

    [Header("Recovering")]
    [Tooltip("Seconds between ducks getting up once the player is focused again.")]
    [SerializeField, Min(0f)] private float getUpInterval = 0.35f;

    private DuckKnockout[] ducks;
    private Vector3 pushDirection;
    private float pushedDistance;
    private float knockoutTimer;
    private float getUpTimer;
    private bool hasContact;
    private bool wasPushedBack;

    public int TotalCount => ducks != null ? ducks.Length : 0;
    public int StandingCount { get; private set; }

    // In Start, because PlayerHorde spawns the ducks in its Awake.
    private void Start()
    {
        ducks = GetComponentsInChildren<DuckKnockout>();
        StandingCount = CountStanding();
    }

    private void Update()
    {
        if (BattleState.IsPushedBack != wasPushedBack)
        {
            wasPushedBack = BattleState.IsPushedBack;
            ResetPushback();
        }

        if (BattleState.IsPushedBack)
        {
            UpdatePushback();
        }
        else
        {
            UpdateRecovery();
        }

        StandingCount = CountStanding();
    }

    /// <summary>Knocks over the closest ducks around a point, but always leaves enough of them standing.</summary>
    public void KnockOutAround(Vector3 centre, float radius, int maxCount)
    {
        for (int i = 0; i < maxCount && CanKnockOut(); i++)
        {
            DuckKnockout victim = FindClosestStanding(centre, radius);

            if (victim == null)
            {
                return;
            }

            Vector3 direction = victim.transform.position - centre;
            direction.y = 0f;
            victim.KnockOut(direction.normalized);
        }
    }

    private void ResetPushback()
    {
        hasContact = false;
        pushedDistance = 0f;
        knockoutTimer = firstKnockoutDelay;
        getUpTimer = getUpInterval;
    }

    private void UpdatePushback()
    {
        if (!IsAnyCrabClose())
        {
            return;
        }

        if (!hasContact)
        {
            // Chosen once per distraction. In a brawl the crabs are all around, so this would jump about.
            hasContact = true;
            pushDirection = GetPushDirection();
        }

        PushDucks();

        knockoutTimer -= Time.deltaTime;

        if (knockoutTimer <= 0f)
        {
            knockoutTimer = knockoutInterval;
            KnockOutNextDuck();
        }
    }

    private void PushDucks()
    {
        float step = Mathf.Min(pushSpeed * Time.deltaTime, maxPushDistance - pushedDistance);

        if (step <= 0f)
        {
            return;
        }

        pushedDistance += step;
        IReadOnlyList<HordeUnit> units = UnitRegistry.GetUnits(Team.Ducks);

        // for, not foreach: no garbage every frame.
        for (int i = 0; i < units.Count; i++)
        {
            units[i].Push(pushDirection * step);
        }
    }

    private void KnockOutNextDuck()
    {
        if (!CanKnockOut())
        {
            return;
        }

        // The duck that is closest to a crab falls.
        DuckKnockout victim = null;
        float shortestDistance = contactDistance;

        foreach (DuckKnockout duck in ducks)
        {
            if (duck.IsStanding && duck.Unit.DistanceToTarget < shortestDistance)
            {
                shortestDistance = duck.Unit.DistanceToTarget;
                victim = duck;
            }
        }

        if (victim != null)
        {
            victim.KnockOut(pushDirection);
        }
    }

    private bool CanKnockOut()
    {
        return CountStanding() > Mathf.CeilToInt(ducks.Length * alwaysStandingShare);
    }

    private DuckKnockout FindClosestStanding(Vector3 centre, float radius)
    {
        DuckKnockout closest = null;
        float shortestSqrDistance = radius * radius;

        foreach (DuckKnockout duck in ducks)
        {
            float sqrDistance = (duck.transform.position - centre).sqrMagnitude;

            if (duck.IsStanding && sqrDistance < shortestSqrDistance)
            {
                shortestSqrDistance = sqrDistance;
                closest = duck;
            }
        }

        return closest;
    }

    private void UpdateRecovery()
    {
        getUpTimer -= Time.deltaTime;

        if (getUpTimer > 0f)
        {
            return;
        }

        getUpTimer = getUpInterval;

        foreach (DuckKnockout duck in ducks)
        {
            if (duck.CanGetUp)
            {
                duck.GetUp();
                return;
            }
        }
    }

    private bool IsAnyCrabClose()
    {
        IReadOnlyList<HordeUnit> units = UnitRegistry.GetUnits(Team.Ducks);

        for (int i = 0; i < units.Count; i++)
        {
            if (units[i].DistanceToTarget < contactDistance)
            {
                return true;
            }
        }

        return false;
    }

    private Vector3 GetPushDirection()
    {
        Vector3 direction = UnitRegistry.GetCentre(Team.Ducks) - UnitRegistry.GetCentre(Team.Crabs);
        direction.y = 0f;

        // Both armies exactly on top of each other: any direction will do.
        return direction.sqrMagnitude > 0.01f ? direction.normalized : Vector3.back;
    }

    private int CountStanding()
    {
        int count = 0;

        foreach (DuckKnockout duck in ducks)
        {
            if (duck.IsStanding) count++;
        }

        return count;
    }
}
