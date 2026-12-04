using UnityEngine;

/// <summary>
/// Builds a thin fog layer that follows the terrain (and the water), for the Custom/GroundFog shader.
/// How the fog looks is set on its material; this script only decides where it is and how tall.
/// The object's position is the middle of the fogged area.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class GroundFog : MonoBehaviour
{
    [Tooltip("Empty = the scene's terrain. Without any terrain the ground is flat, at this object's height.")]
    [SerializeField] private Terrain _terrain;

    [Tooltip("Width and length of the fogged area in metres.")]
    [SerializeField, Min(10f)] private float _size = 1000f;

    [Tooltip("How high the fog reaches above the ground, in metres.")]
    [SerializeField, Min(0.1f)] private float _height = 2.2f;

    [Tooltip("Metres over which the fog fades out at the outer edge.")]
    [SerializeField, Min(1f)] private float _edgeFade = 60f;

    [Tooltip("The fog never goes lower than this, so it lies on top of the water.")]
    [SerializeField] private float _waterLevel = 2f;

    [Tooltip("Metres between the points where the terrain height is measured.")]
    [SerializeField, Min(1f)] private float _cellSize = 5f;

    private Mesh _mesh;
    private bool _needsRebuild;

    private void OnEnable()
    {
        Rebuild();
    }

    private void OnDisable()
    {
        if (_mesh == null) return;

        GetComponent<MeshFilter>().sharedMesh = null;
        if (Application.isPlaying) Destroy(_mesh);
        else DestroyImmediate(_mesh);
        _mesh = null;
    }

    // Changing a mesh inside OnValidate gives warnings, so just remember to do it.
    private void OnValidate()
    {
        _needsRebuild = true;
    }

    private void Update()
    {
        if (!_needsRebuild && !transform.hasChanged) return;
        Rebuild();
    }

    private void Rebuild()
    {
        _needsRebuild = false;
        transform.hasChanged = false;

        Terrain terrain = _terrain != null ? _terrain : Terrain.activeTerrain;

        if (_mesh == null)
        {
            // Not saved with the scene: it is rebuilt every time.
            _mesh = new Mesh { name = "Ground Fog", hideFlags = HideFlags.HideAndDontSave };
        }

        int cells = Mathf.Clamp(Mathf.CeilToInt(_size / _cellSize), 1, 250); // 251 x 251 points still fits a 16-bit mesh
        int points = cells + 1;
        float step = _size / cells;
        float half = _size * 0.5f;

        var vertices = new Vector3[points * points];
        var groundAndFade = new Vector2[points * points];
        var triangles = new int[cells * cells * 6];

        for (int z = 0, i = 0; z < points; z++)
        {
            for (int x = 0; x < points; x++, i++)
            {
                float offsetX = x * step - half;
                float offsetZ = z * step - half;
                Vector3 world = transform.position + new Vector3(offsetX, 0f, offsetZ);

                float ground = terrain != null
                    ? terrain.SampleHeight(world) + terrain.transform.position.y
                    : transform.position.y;
                ground = Mathf.Max(ground, _waterLevel);
                world.y = ground + _height;

                float distanceFromMiddle = new Vector2(offsetX, offsetZ).magnitude;
                float fade = Mathf.SmoothStep(0f, 1f, (half - distanceFromMiddle) / _edgeFade);

                vertices[i] = transform.InverseTransformPoint(world);
                groundAndFade[i] = new Vector2(ground, fade);
            }
        }

        for (int z = 0, t = 0; z < cells; z++)
        {
            for (int x = 0; x < cells; x++, t += 6)
            {
                int corner = z * points + x;
                triangles[t] = corner;
                triangles[t + 1] = corner + points;
                triangles[t + 2] = corner + 1;
                triangles[t + 3] = corner + 1;
                triangles[t + 4] = corner + points;
                triangles[t + 5] = corner + points + 1;
            }
        }

        _mesh.Clear();
        _mesh.vertices = vertices;
        _mesh.uv = groundAndFade;
        _mesh.triangles = triangles;
        _mesh.RecalculateBounds();

        GetComponent<MeshFilter>().sharedMesh = _mesh;
    }
}
