using System.Collections;
using UnityEngine;

/// <summary>
/// Makes a crab a boss: while it's fighting, it jumps up now and then and slams the ground,
/// which knocks over the closest ducks for a moment. Put it on the boss prefab root, next to HordeUnit.
/// </summary>
[RequireComponent(typeof(HordeUnit))]
public class BossCrab : MonoBehaviour
{
    [Tooltip("The model child that jumps. Found automatically if left empty.")]
    [SerializeField] private TerrainAligner model;

    [Header("Slam")]
    [Tooltip("Seconds of fighting between slams.")]
    [SerializeField, Min(1f)] private float slamInterval = 7f;

    [Tooltip("Ducks within this many metres can be knocked over.")]
    [SerializeField, Min(0f)] private float slamRadius = 13f;

    [Tooltip("The most ducks one slam can knock over.")]
    [SerializeField, Min(0)] private int maxKnockouts = 3;

    [SerializeField, Min(0f)] private float cameraShake = 0.6f;

    [Header("Jump")]
    [SerializeField, Min(0f)] private float jumpHeight = 4f;
    [SerializeField, Min(0.05f)] private float riseDuration = 0.7f;
    [SerializeField, Min(0.05f)] private float dropDuration = 0.15f;

    private HordeUnit unit;
    private DuckPushback ducks;
    private BattleCamera battleCamera;
    private float slamTimer;

    private void Awake()
    {
        unit = GetComponent<HordeUnit>();

        if (model == null)
        {
            model = GetComponentInChildren<TerrainAligner>();
        }

        // The boss is spawned during the battle, so these can't be dragged in. Once is fine.
        ducks = FindFirstObjectByType<DuckPushback>();
        battleCamera = FindFirstObjectByType<BattleCamera>();
    }

    private void OnEnable()
    {
        slamTimer = slamInterval;
    }

    private void OnDisable()
    {
        // It can be beaten in the middle of a jump, and it's used again later.
        SetHeight(0f);
    }

    private void Update()
    {
        if (!BattleState.IsFighting || !unit.IsInRange)
        {
            return;
        }

        slamTimer -= Time.deltaTime;

        if (slamTimer <= 0f)
        {
            slamTimer = slamInterval;
            StartCoroutine(Slam());
        }
    }

    private IEnumerator Slam()
    {
        for (float time = 0f; time < riseDuration; time += Time.deltaTime)
        {
            // Fast at first and slow at the top, like a real jump.
            float t = time / riseDuration;
            SetHeight(jumpHeight * (1f - ((1f - t) * (1f - t))));
            yield return null;
        }

        for (float time = 0f; time < dropDuration; time += Time.deltaTime)
        {
            SetHeight(jumpHeight * (1f - (time / dropDuration)));
            yield return null;
        }

        SetHeight(0f);

        // The player may have lost focus or got a break while the boss was in the air.
        if (BattleState.IsFighting)
        {
            HitGround();
        }
    }

    private void HitGround()
    {
        if (battleCamera != null)
        {
            battleCamera.Shake(cameraShake);
        }

        if (ducks != null)
        {
            ducks.KnockOutAround(transform.position, slamRadius, maxKnockouts);
        }
    }

    private void SetHeight(float height)
    {
        model.transform.localPosition = Vector3.up * height;
    }
}
