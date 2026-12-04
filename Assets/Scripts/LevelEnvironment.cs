using UnityEngine;

/// <summary>
/// The root of a level's environment prefab. Tells the battle where everybody starts,
/// so the same battle scene works in any environment.
/// </summary>
public class LevelEnvironment : MonoBehaviour
{
    [Tooltip("Where the ducks stand at the start. Its blue arrow (Z) is the way they face.")]
    [SerializeField] private Transform playerStart;

    [Tooltip("Where the first horde stands at the start.")]
    [SerializeField] private Transform enemyStart;

    [Tooltip("Where the next hordes and the reinforcements come from, in this order.")]
    [SerializeField] private Transform[] spawnPoints;

    public Transform PlayerStart => playerStart;
    public Transform EnemyStart => enemyStart;
    public Transform[] SpawnPoints => spawnPoints;

    private void OnDrawGizmos()
    {
        DrawPoint(playerStart, Color.yellow);
        DrawPoint(enemyStart, Color.red);

        if (spawnPoints == null)
        {
            return;
        }

        foreach (Transform point in spawnPoints)
        {
            DrawPoint(point, new Color(1f, 0.4f, 0.2f));
        }
    }

    private static void DrawPoint(Transform point, Color color)
    {
        if (point == null)
        {
            return;
        }

        Gizmos.color = color;
        Gizmos.DrawWireSphere(point.position, 3f);
        Gizmos.DrawRay(point.position, point.forward * 8f);
    }
}
