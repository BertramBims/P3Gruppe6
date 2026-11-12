using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Follows the middle of the battle and zooms out as the armies spread apart.
/// Put it on the Main Camera. It reads unit positions from UnitRegistry,
/// so reinforcements and disabled crabs are handled automatically.
/// </summary>
public class BattleCamera : MonoBehaviour
{
    [Header("Who to Frame")]
    [SerializeField] private bool includeDucks = true;
    [SerializeField] private bool includeCrabs = true;

    [Header("Angle")]
    [Tooltip("Direction from the battle's centre to the camera. (0, 1, -0.8) = above and behind, looking down at about 50°.")]
    [SerializeField] private Vector3 viewDirection = new Vector3(0f, 1f, -0.8f);

    [Header("Zoom")]
    [Tooltip("Closest the camera gets, used when the units are bunched up.")]
    [SerializeField, Min(1f)] private float minDistance = 12f;

    [Tooltip("Furthest the camera goes, however far apart the units are.")]
    [SerializeField, Min(1f)] private float maxDistance = 35f;

    [Tooltip("Extra camera distance per metre of battlefield width. 0 = never zoom.")]
    [SerializeField, Min(0f)] private float distancePerMetre = 0.8f;

    [Header("Smoothing")]
    [Tooltip("Roughly how many seconds the camera takes to catch up. Higher = floatier.")]
    [SerializeField, Min(0f)] private float followSmoothTime = 0.4f;

    [Tooltip("Zoom is smoothed more than movement, so it doesn't 'breathe' every time a crab dies.")]
    [SerializeField, Min(0f)] private float zoomSmoothTime = 0.8f;

    private Vector3 focusPoint;
    private Vector3 focusVelocity;
    private float currentDistance;
    private float distanceVelocity;
    private bool hasFocus;

    // LateUpdate runs after every unit has moved this frame, so the camera never lags a frame behind.
    private void LateUpdate()
    {
        if (!TryGetBattleBounds(out Bounds bounds))
        {
            // No units: stay where we are instead of snapping to the world origin.
            return;
        }

        Vector3 targetFocus = bounds.center;
        float battleWidth = Mathf.Max(bounds.size.x, bounds.size.z);
        float targetDistance = Mathf.Clamp(minDistance + (battleWidth * distancePerMetre), minDistance, maxDistance);

        if (!hasFocus)
        {
            // First frame: jump straight there, so the game doesn't start with the camera swooping in.
            focusPoint = targetFocus;
            currentDistance = targetDistance;
            hasFocus = true;
        }
        else
        {
            focusPoint = Vector3.SmoothDamp(focusPoint, targetFocus, ref focusVelocity, followSmoothTime);
            currentDistance = Mathf.SmoothDamp(currentDistance, targetDistance, ref distanceVelocity, zoomSmoothTime);
        }

        ApplyTransform();
    }

    private void ApplyTransform()
    {
        Vector3 direction = viewDirection.sqrMagnitude > 0.0001f ? viewDirection.normalized : Vector3.up;

        transform.position = focusPoint + (direction * currentDistance);
        transform.rotation = Quaternion.LookRotation(-direction, Vector3.up);
    }

    private bool TryGetBattleBounds(out Bounds bounds)
    {
        bounds = default;
        bool hasAny = false;

        if (includeDucks)
        {
            hasAny |= EncapsulateTeam(UnitRegistry.GetUnits(Team.Ducks), ref bounds, hasAny);
        }

        if (includeCrabs)
        {
            hasAny |= EncapsulateTeam(UnitRegistry.GetUnits(Team.Crabs), ref bounds, hasAny);
        }

        return hasAny;
    }

    private static bool EncapsulateTeam(IReadOnlyList<HordeUnit> units, ref Bounds bounds, bool hasStarted)
    {
        bool addedAny = false;

        // for, not foreach: no garbage every frame.
        for (int i = 0; i < units.Count; i++)
        {
            Vector3 position = units[i].transform.position;

            if (!hasStarted && !addedAny)
            {
                // Start the box at the first unit, not at (0,0,0), or the world origin gets dragged into the frame.
                bounds = new Bounds(position, Vector3.zero);
            }
            else
            {
                bounds.Encapsulate(position);
            }

            addedAny = true;
        }

        return addedAny;
    }
}