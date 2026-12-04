using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// A floating damage number that rises, fades out and always faces the camera.
/// Popups are pooled, because a big battle can spawn many of them per second.
/// </summary>
public class DamagePopup : MonoBehaviour
{
    // At this distance from the camera a number has its normal size. Further away it grows,
    // and closer it shrinks, so it's always equally easy to read on the screen.
    private const float ReferenceDistance = 30f;

    private static readonly Stack<DamagePopup> Pool = new Stack<DamagePopup>();
    private static Camera cachedCamera;

    private TextMeshPro text;
    private float age;
    private float lifetime;
    private float riseSpeed;
    private Vector3 drift;
    private Color color;

    /// <summary>Shows a number at a world position. The material gives it its outline, and draws it on top of everything.</summary>
    public static void Spawn(Vector3 position, int amount, Color color, Material material, float size = 16f, float lifetime = 1f, float riseSpeed = 3.5f)
    {
        DamagePopup popup = TakeFromPool();

        popup.transform.position = position;
        popup.text.text = amount.ToString();
        popup.text.fontSize = size;
        if (material != null) popup.text.fontSharedMaterial = material;
        popup.color = color;
        popup.text.color = color;
        popup.lifetime = lifetime;
        popup.riseSpeed = riseSpeed;

        // A little sideways drift, so numbers from simultaneous hits don't sit on top of each other.
        popup.drift = new Vector3(Random.Range(-2f, 2f), 0f, Random.Range(-0.5f, 0.5f));
        popup.age = 0f;
        popup.FaceCamera(1f);
        popup.gameObject.SetActive(true);
    }

    // Leaving a scene destroys its popups, but this static pool survives and still lists them.
    // Unity treats a destroyed popup as null, so those are skipped here.
    private static DamagePopup TakeFromPool()
    {
        while (Pool.Count > 0)
        {
            DamagePopup popup = Pool.Pop();

            if (popup != null)
            {
                return popup;
            }
        }

        return Create();
    }

    private static DamagePopup Create()
    {
        var go = new GameObject("DamagePopup");
        var popup = go.AddComponent<DamagePopup>();

        popup.text = go.AddComponent<TextMeshPro>();
        popup.text.alignment = TextAlignmentOptions.Center;
        popup.text.fontStyle = FontStyles.Bold;
        popup.text.textWrappingMode = TextWrappingModes.NoWrap;

        go.SetActive(false);
        return popup;
    }

    private void Update()
    {
        age += Time.deltaTime;

        if (age >= lifetime)
        {
            gameObject.SetActive(false);
            Pool.Push(this);
            return;
        }

        float t = age / lifetime;

        transform.position += (Vector3.up * riseSpeed + drift) * Time.deltaTime;

        // Pops in a little bigger, settles, then fades over the second half of its life.
        float scale = 1f + Mathf.Sin(Mathf.Clamp01(t * 4f) * Mathf.PI) * 0.35f;
        FaceCamera(scale);

        Color c = color;
        c.a = t < 0.5f ? 1f : 1f - (t - 0.5f) * 2f;
        text.color = c;
    }

    private void FaceCamera(float scale)
    {
        if (cachedCamera == null)
            cachedCamera = Camera.main;

        if (cachedCamera == null) return;

        Transform view = cachedCamera.transform;
        float distance = Vector3.Dot(transform.position - view.position, view.forward);

        transform.rotation = view.rotation;
        transform.localScale = Vector3.one * (scale * Mathf.Max(0f, distance) / ReferenceDistance);
    }
}
