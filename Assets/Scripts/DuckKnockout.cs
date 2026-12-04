using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Lets one duck be knocked over and get up again. A fallen duck leaves the UnitRegistry,
/// so the crabs ignore it and the camera doesn't wait for it.
/// Put it on the duck prefab root, next to HordeUnit. DuckPushback decides who falls.
/// </summary>
[RequireComponent(typeof(HordeUnit))]
public class DuckKnockout : MonoBehaviour
{
    private enum State
    {
        Standing,
        Falling,
        Down,
        GettingUp
    }

    [Tooltip("The model child that tips over. Found automatically if left empty.")]
    [SerializeField] private TerrainAligner model;

    [Header("Falling")]
    [Tooltip("How the model lies on the ground, compared with standing. X -90 = flat on its back.")]
    [SerializeField] private Vector3 downRotation = new Vector3(-90f, 0f, 0f);
    [SerializeField, Min(0f)] private float knockDistance = 2.5f;
    [SerializeField, Min(0f)] private float hopHeight = 1.5f;
    [SerializeField, Min(0.05f)] private float fallDuration = 0.5f;

    [Header("Lying down")]
    [Tooltip("The fallen duck rocks from side to side by this many degrees.")]
    [SerializeField, Range(0f, 30f)] private float rockAngle = 8f;
    [SerializeField, Min(0f)] private float rockSpeed = 3f;

    [Tooltip("A fallen duck stays down for at least this many seconds.")]
    [SerializeField, Min(0f)] private float minimumDownTime = 2f;

    [Header("Getting up")]
    [SerializeField, Min(0.05f)] private float getUpDuration = 0.4f;

    private HordeUnit unit;
    private NavMeshAgent agent;
    private Renderer[] renderers;
    private State state = State.Standing;
    private Quaternion downPose;
    private float downLift;
    private float downTimer;

    public HordeUnit Unit => unit;
    public bool IsStanding => state == State.Standing;
    public bool CanGetUp => state == State.Down && downTimer <= 0f;

    private void Awake()
    {
        unit = GetComponent<HordeUnit>();
        agent = GetComponent<NavMeshAgent>();

        if (model == null)
        {
            model = GetComponentInChildren<TerrainAligner>();
        }

        renderers = model.GetComponentsInChildren<Renderer>();
        downPose = Quaternion.Euler(downRotation);
    }

    private void Update()
    {
        if (state == State.Down)
        {
            downTimer -= Time.deltaTime;

            float angle = Mathf.Sin(Time.time * rockSpeed) * rockAngle;
            model.transform.localRotation = Quaternion.AngleAxis(angle, Vector3.forward) * downPose;
        }
    }

    public void KnockOut(Vector3 direction)
    {
        if (!IsStanding)
        {
            return;
        }

        state = State.Falling;

        // Order matters: the unit still uses its agent while it's being switched off.
        unit.enabled = false;
        agent.enabled = false;
        model.enabled = false; // it would keep the model upright

        downLift = MeasureDownLift();
        StartCoroutine(Fall(GetLandingPoint(direction)));
    }

    public void GetUp()
    {
        if (CanGetUp)
        {
            state = State.GettingUp;
            StartCoroutine(StandUp());
        }
    }

    private IEnumerator Fall(Vector3 landingPoint)
    {
        Vector3 startPoint = transform.position;
        Quaternion startPose = model.transform.localRotation;

        for (float time = 0f; time < fallDuration; time += Time.deltaTime)
        {
            float t = time / fallDuration;
            float hop = Mathf.Sin(t * Mathf.PI) * hopHeight;

            transform.position = Vector3.Lerp(startPoint, landingPoint, t);
            SetModel(Quaternion.Slerp(startPose, downPose, t), (downLift * t) + hop);
            yield return null;
        }

        transform.position = landingPoint;
        SetModel(downPose, downLift);
        downTimer = minimumDownTime;
        state = State.Down;
    }

    private IEnumerator StandUp()
    {
        Quaternion startPose = model.transform.localRotation;

        for (float time = 0f; time < getUpDuration; time += Time.deltaTime)
        {
            float t = Mathf.SmoothStep(0f, 1f, time / getUpDuration);

            SetModel(Quaternion.Slerp(startPose, Quaternion.identity, t), downLift * (1f - t));
            yield return null;
        }

        SetModel(Quaternion.identity, 0f);

        model.enabled = true;
        agent.enabled = true;
        unit.enabled = true;
        state = State.Standing;
    }

    private void SetModel(Quaternion pose, float lift)
    {
        model.transform.localRotation = pose;
        model.transform.localPosition = Vector3.up * lift;
    }

    private Vector3 GetLandingPoint(Vector3 direction)
    {
        Vector3 point = transform.position + (direction * knockDistance);

        // Stay on the NavMesh, or the duck couldn't walk after getting up.
        return NavMesh.SamplePosition(point, out NavMeshHit hit, knockDistance + 1f, NavMesh.AllAreas)
            ? hit.position
            : transform.position;
    }

    // The models have different shapes and pivots. This finds out how far a lying model
    // has to be lifted, so it lies on the ground instead of sinking into it.
    private float MeasureDownLift()
    {
        Quaternion pose = model.transform.localRotation;

        SetModel(Quaternion.identity, 0f);
        float standingBottom = GetBottom();

        SetModel(downPose, 0f);
        float lyingBottom = GetBottom();

        SetModel(pose, 0f);
        return standingBottom - lyingBottom;
    }

    private float GetBottom()
    {
        float bottom = float.MaxValue;

        foreach (Renderer modelRenderer in renderers)
        {
            bottom = Mathf.Min(bottom, modelRenderer.bounds.min.y);
        }

        return bottom;
    }
}
