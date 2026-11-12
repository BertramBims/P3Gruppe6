using UnityEngine;

/// <summary>
/// Tilts the visual model to follow the slope of the ground under it.
/// Put this on the MODEL CHILD of a unit, not on the root with the NavMeshAgent.
/// The root handles po
/// sition and facing; this only adds a smoothed, clamped tilt.
/// </summary>
public class TerrainAligner : MonoBehaviour
{
    [Header("Ground Detection")]
    [Tooltip("Only the terrain/ground layer. Do NOT include the units' own layer, or the ray hits the duck itself.")]
    [SerializeField] private LayerMask groundLayers;

    [Tooltip("How far above the unit the ray starts.")]
    [SerializeField, Min(0.1f)] private float rayStartHeight = 1f;

    [Tooltip("How far down the ray reaches.")]
    [SerializeField, Min(0.1f)] private float rayLength = 3f;

    [Header("Tilt")]
    [Tooltip("0 = always upright, 1 = fully match the slope.")]
    [SerializeField, Range(0f, 1f)] private float tiltAmount = 0.7f;

    [Tooltip("Never tilt more than this, so steep spots don't make the model lie down.")]
    [SerializeField, Range(0f, 60f)] private float maxTiltAngle = 25f;

    [Tooltip("Higher = snappier, lower = smoother.")]
    [SerializeField, Min(0f)] private float smoothing = 10f;

    private Transform root;
    private Quaternion currentTilt = Quaternion.identity;

    private void Awake()
    {
        root = transform.parent;

        if (root == null)
        {
            Debug.LogWarning($"{name}: TerrainAligner must be on a child of the unit root.", this);
            enabled = false;
            return;
        }

        if (groundLayers.value == 0)
        {
            Debug.LogWarning($"{name}: No ground layer set on TerrainAligner. The model will stay upright.", this);
        }
    }

    // LateUpdate runs after HordeUnit has turned the root this frame.
    private void LateUpdate()
    {
        Quaternion targetTilt = Quaternion.FromToRotation(Vector3.up, GetBlendedUp());
        targetTilt = ClampTilt(targetTilt);

        // Frame-rate independent smoothing (see notes).
        float blend = 1f - Mathf.Exp(-smoothing * Time.deltaTime);
        currentTilt = Quaternion.Slerp(currentTilt, targetTilt, blend);

        // Turn first (root's yaw), then tilt in world space on top.
        transform.rotation = currentTilt * root.rotation;
    }

    private Vector3 GetBlendedUp()
    {
        if (groundLayers.value == 0)
        {
            return Vector3.up;
        }

        Vector3 origin = root.position + (Vector3.up * rayStartHeight);

        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, rayStartHeight + rayLength, groundLayers, QueryTriggerInteraction.Ignore))
        {
            return Vector3.Slerp(Vector3.up, hit.normal, tiltAmount);
        }

        return Vector3.up;
    }

    private Quaternion ClampTilt(Quaternion tilt)
    {
        float angle = Quaternion.Angle(Quaternion.identity, tilt);

        if (angle <= maxTiltAngle || angle < 0.001f)
        {
            return tilt;
        }

        return Quaternion.Slerp(Quaternion.identity, tilt, maxTiltAngle / angle);
    }
}