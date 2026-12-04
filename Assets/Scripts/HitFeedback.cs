using UnityEngine;

/// <summary>
/// Makes a unit react when it takes damage: its colours flash, it squashes for a moment,
/// and a damage number floats up. Put it on the crab prefab root, next to UnitHealth.
/// </summary>
[RequireComponent(typeof(UnitHealth))]
public class HitFeedback : MonoBehaviour
{
    [Header("Flash")]
    [Tooltip("HDR colour the model is tinted with at the moment of impact. Values above 1 make it glow brighter.")]
    [ColorUsage(true, true)]
    [SerializeField] private Color flashColor = new Color(3f, 1.2f, 1.2f, 1f);
    [SerializeField, Min(0.01f)] private float flashDuration = 0.18f;

    [Header("Squash")]
    [Tooltip("How much the unit puffs up on impact (0.15 = 15% bigger).")]
    [SerializeField, Range(0f, 0.5f)] private float punchScale = 0.18f;

    [Header("Damage number")]
    [SerializeField] private bool showDamageNumber = true;
    [SerializeField] private Color numberColor = new Color(1f, 0.9f, 0.3f);
    [Tooltip("Outline, thickness and drawing on top of everything. Without it the numbers are plain text.")]
    [SerializeField] private Material numberMaterial;
    [SerializeField] private float numberSize = 16f;
    [SerializeField] private float numberHeight = 1.6f;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private struct Slot
    {
        public Renderer renderer;
        public int materialIndex;
        public int colorId;
        public Color baseColor;
    }

    private UnitHealth health;
    private Slot[] slots;
    private MaterialPropertyBlock block;
    private Vector3 baseScale;
    private float timer;      // counts down from flashDuration
    private bool animating;

    private void Awake()
    {
        health = GetComponent<UnitHealth>();
        block = new MaterialPropertyBlock();
        baseScale = transform.localScale;
        CacheRenderers();
    }

    private void OnEnable()
    {
        health.DamageTaken += HandleDamageTaken;

        // Pooled crabs are re-enabled after dying: start from a clean look.
        animating = false;
        timer = 0f;
        transform.localScale = baseScale;
        ApplyFlash(0f);
    }

    private void OnDisable()
    {
        health.DamageTaken -= HandleDamageTaken;
    }

    private void CacheRenderers()
    {
        var list = new System.Collections.Generic.List<Slot>();

        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            // Skip particle systems, trails and so on: only meshes should flash.
            if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) continue;

            Material[] mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;

                int id;
                if (mats[i].HasProperty(BaseColorId)) id = BaseColorId;        // URP / HDRP
                else if (mats[i].HasProperty(ColorId)) id = ColorId;           // Built-in
                else continue;

                list.Add(new Slot
                {
                    renderer = r,
                    materialIndex = i,
                    colorId = id,
                    baseColor = mats[i].GetColor(id)
                });
            }
        }

        slots = list.ToArray();
    }

    private void HandleDamageTaken(int amount)
    {
        timer = flashDuration;
        animating = true;

        if (showDamageNumber)
        {
            Vector3 pos = transform.position + Vector3.up * numberHeight;
            DamagePopup.Spawn(pos, amount, numberColor, numberMaterial, numberSize);
        }
    }

    private void Update()
    {
        if (!animating) return;

        timer -= Time.deltaTime;
        float t = Mathf.Clamp01(timer / flashDuration); // 1 at impact -> 0 when done

        ApplyFlash(t);
        transform.localScale = baseScale * (1f + punchScale * t * t);

        if (timer <= 0f)
        {
            animating = false;
            transform.localScale = baseScale;
        }
    }

    // amount: 0 = normal colours, 1 = full flash colour.
    private void ApplyFlash(float amount)
    {
        if (slots == null) return;

        foreach (Slot s in slots)
        {
            if (s.renderer == null) continue;

            s.renderer.GetPropertyBlock(block, s.materialIndex);
            block.SetColor(s.colorId, Color.Lerp(s.baseColor, flashColor, amount));
            s.renderer.SetPropertyBlock(block, s.materialIndex);
        }
    }
}
