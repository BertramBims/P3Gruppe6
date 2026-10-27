using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEditor.Tilemaps;

public class LevelUpFeedback : MonoBehaviour
{
    [Header("Pop animation")]
    public float popScale = 1.15f;
    public float popDuration = 0.18f;
    public float settleDuration = 0.25f;

    [Header("Floating text")]
    public TMP_Text floatTextPrefab;
    public Transform floatSpawnPoint;
    public float floatRise = 60f;
    public float floatDuration = 1.1f;

    [Header("XP bar flash")]
    public Image xpBarFill;
    public Color flashColor = Color.yellow;
    public float flashDuration = 0.35f;

    private DuckSoldierCard card;
    private Vector3 baseScale;
    private Color baseBarColor;

    void Awake()
    {
        card = GetComponent<DuckSoldierCard>();
        baseScale = transform.localScale;
        if (xpBarFill != null ) baseBarColor = xpBarFill.color;
    }

    public void PlayLevelUp()
    {
        StopAllCoroutines();
        StartCoroutine(LevelUpSequence());
    }

    private IEnumerator LevelUpSequence()
    {
        // 1. Pop the card up.
        yield return StartCoroutine(ScaleTo(baseScale * popScale, popDuration));

        // 2. Flash the XP bar.
        if (xpBarFill != null)
            StartCoroutine(FlashBar());

        // 3. Spawn the floating text.
        if (floatTextPrefab != null && floatSpawnPoint != null)
            SpawnFloatText();

        // 4. Settle back down.
        yield return StartCoroutine(ScaleTo(baseScale, settleDuration));
    }

    private IEnumerator ScaleTo(Vector3 target, float duration)
    {
        float t = 0f;
        Vector3 start = transform.localScale;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            transform.localScale = Vector3.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        transform.localScale = target;
    }

    private void SpawnFloatText()
    {
        var txt = Instantiate(floatTextPrefab, floatSpawnPoint.position,
            floatSpawnPoint.rotation, floatSpawnPoint);
        txt.text = "+1 Level!";
        StartCoroutine(FloatUpAndFade(txt));
    }

    private IEnumerator FloatUpAndFade(TMP_Text txt)
    {
        float t = 0f;
        Vector3 startPos = txt.transform.position;
        Color startColor = txt.color;

        while (t < 1f)
        {
            t += Time.deltaTime / floatDuration;
            txt.transform.position = startPos + Vector3.up * (floatRise * t);
            txt.color = new Color(startColor.r, startColor.g, startColor.b, 1f - 1);
            yield return null;
        }
        Destroy(txt.gameObject);
    }

    private IEnumerator FlashBar()
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / flashDuration;
            xpBarFill.color = Color.Lerp(flashColor, baseBarColor, Mathf.SmoothStep(0, 1f, t));
            yield return null;
        }
        xpBarFill.color = baseBarColor;
    }
}
