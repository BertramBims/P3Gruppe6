using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Third-person camera for the whole duck army: it sits behind the rearmost duck, a bit above,
/// and looks the way the ducks are marching (towards the crabs).
/// While the armies are fighting it keeps its direction, and when a new crab horde
/// appears somewhere else it swings around behind the ducks again.
/// Put it on the Main Camera. It reads unit positions from UnitRegistry.
/// </summary>
[RequireComponent(typeof(Camera))]
public class BattleCamera : MonoBehaviour
{
    [Header("Position")]
    [Tooltip("Metres between the camera and the rearmost duck.")]
    [SerializeField, Min(1f)] private float distanceBehind = 13f;

    [Tooltip("Camera height above the ducks, in metres.")]
    [SerializeField, Min(1f)] private float height = 11f;

    [Tooltip("The camera looks at a point this far in front of the army's centre. Higher = more horizon, lower = more ducks.")]
    [SerializeField, Min(0f)] private float lookAhead = 10f;

    [Tooltip("How much of a wide army should fit on screen. 1 = exactly the whole width at the rearmost duck, 0 = never move back for it.")]
    [SerializeField, Range(0f, 1.5f)] private float fitWidth = 0.8f;

    [Tooltip("The camera never goes further than this from the army's centre, even if a duck is left far behind.")]
    [SerializeField, Min(5f)] private float maxDistance = 45f;

    [Tooltip("How far past the edge of the walkable ground the camera may go. Keeps it out of trees and walls.")]
    [SerializeField, Min(0f)] private float maxPastEdge = 10f;

    [Header("Direction")]
    [Tooltip("When the middle of the crabs is closer than this to the middle of the ducks, it's a brawl: the camera keeps its direction.")]
    [SerializeField, Min(0f)] private float holdDirectionWithin = 15f;

    [Tooltip("Roughly how many seconds it takes to swing around when the ducks march in a new direction.")]
    [SerializeField, Min(0.05f)] private float turnSmoothTime = 1.5f;

    [Tooltip("Fastest the camera may swing around, in degrees per second.")]
    [SerializeField, Min(1f)] private float maxTurnSpeed = 60f;

    [Header("Smoothing")]
    [Tooltip("Roughly how many seconds the camera takes to catch up. Higher = floatier.")]
    [SerializeField, Min(0.01f)] private float followSmoothTime = 0.4f;

    [Tooltip("Same, for moving closer or further away. Keep it higher, so the view doesn't 'breathe'.")]
    [SerializeField, Min(0.01f)] private float zoomSmoothTime = 1.2f;

    [Header("Shake")]
    [Tooltip("How fast a shake dies out, in metres per second. Higher = shorter.")]
    [SerializeField, Min(0.1f)] private float shakeFade = 1.5f;

    private Camera cam;
    private float shakeStrength;

    private Vector3 focusPoint;
    private Vector3 focusVelocity;
    private float yaw;
    private float targetYaw;
    private float yawVelocity;
    private float distance;
    private float distanceVelocity;
    private bool hasFocus;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        targetYaw = transform.eulerAngles.y;
    }

    /// <summary>Strength is how far the camera jumps, in metres. Used for heavy hits.</summary>
    public void Shake(float strength)
    {
        shakeStrength = Mathf.Max(shakeStrength, strength);
    }

    // LateUpdate runs after every unit has moved this frame, so the camera never lags a frame behind.
    private void LateUpdate()
    {
        IReadOnlyList<HordeUnit> ducks = UnitRegistry.GetUnits(Team.Ducks);

        if (ducks.Count == 0)
        {
            // Nobody to follow: stay where we are.
            return;
        }

        Vector3 duckCentre = UnitRegistry.GetCentre(Team.Ducks);
        UpdateTargetYaw(duckCentre);

        if (!hasFocus)
        {
            // First frame: jump straight there, so the game doesn't start with the camera swooping in.
            focusPoint = duckCentre;
            yaw = targetYaw;
            distance = GetTargetDistance(ducks, duckCentre);
            hasFocus = true;
        }
        else if (Time.deltaTime > 0f) // the Escape menu stops time
        {
            focusPoint = Vector3.SmoothDamp(focusPoint, duckCentre, ref focusVelocity, followSmoothTime);
            yaw = Mathf.SmoothDampAngle(yaw, targetYaw, ref yawVelocity, turnSmoothTime, maxTurnSpeed);
            distance = Mathf.SmoothDamp(distance, GetTargetDistance(ducks, duckCentre), ref distanceVelocity, zoomSmoothTime);
        }

        StayInsideLevel();
        ApplyTransform();
    }

    // The walkable ground (the NavMesh) ends at trees and walls, so its edge is also the camera's limit.
    private void StayInsideLevel()
    {
        if (!NavMesh.SamplePosition(focusPoint, out NavMeshHit start, height, NavMesh.AllAreas))
        {
            return;
        }

        Vector3 behind = start.position - (Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * distance);

        if (NavMesh.Raycast(start.position, behind, out NavMeshHit edge, NavMesh.AllAreas) && edge.distance + maxPastEdge < distance)
        {
            distance = edge.distance + maxPastEdge;
            distanceVelocity = 0f;
        }
    }

    /// <summary>The marching direction is from the middle of the ducks to the middle of the crabs.</summary>
    private void UpdateTargetYaw(Vector3 duckCentre)
    {
        IReadOnlyList<HordeUnit> crabs = UnitRegistry.GetUnits(Team.Crabs);

        if (crabs.Count == 0)
        {
            // Between two hordes: keep looking the same way.
            return;
        }

        Vector3 toCrabs = UnitRegistry.GetCentre(Team.Crabs) - duckCentre;
        toCrabs.y = 0f;

        // In a brawl the crabs are all around the ducks, so this direction would jump about.
        // On the very first frame we need a direction no matter what.
        bool isBrawl = toCrabs.sqrMagnitude < holdDirectionWithin * holdDirectionWithin;

        if ((isBrawl && hasFocus) || toCrabs.sqrMagnitude < 0.01f)
        {
            return;
        }

        targetYaw = Mathf.Atan2(toCrabs.x, toCrabs.z) * Mathf.Rad2Deg;
    }

    /// <summary>How far behind the army's centre the camera must be to have every duck in front of it.</summary>
    private float GetTargetDistance(IReadOnlyList<HordeUnit> ducks, Vector3 duckCentre)
    {
        Quaternion facing = Quaternion.Euler(0f, yaw, 0f);
        Vector3 forward = facing * Vector3.forward;
        Vector3 right = facing * Vector3.right;

        float rear = 0f;
        float halfWidth = 0f;

        // for, not foreach: no garbage every frame.
        for (int i = 0; i < ducks.Count; i++)
        {
            Vector3 offset = ducks[i].transform.position - duckCentre;
            rear = Mathf.Max(rear, -Vector3.Dot(offset, forward));
            halfWidth = Mathf.Max(halfWidth, Mathf.Abs(Vector3.Dot(offset, right)));
        }

        float tanHalfView = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * cam.aspect;
        float behindForWidth = halfWidth * fitWidth / tanHalfView;

        return Mathf.Min(rear + Mathf.Max(distanceBehind, behindForWidth), maxDistance);
    }

    private void ApplyTransform()
    {
        Vector3 forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;

        Vector3 position = focusPoint - (forward * distance) + (Vector3.up * height);
        Vector3 lookAt = focusPoint + (forward * lookAhead);

        Quaternion rotation = Quaternion.LookRotation(lookAt - position, Vector3.up);

        if (shakeStrength > 0f && Time.deltaTime > 0f)
        {
            // Only the position shakes, so the picture moves a little but doesn't spin.
            position += Random.insideUnitSphere * shakeStrength;
            shakeStrength = Mathf.MoveTowards(shakeStrength, 0f, shakeFade * Time.deltaTime);
        }

        transform.SetPositionAndRotation(position, rotation);
    }
}
