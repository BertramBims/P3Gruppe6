using TMPro;
using UnityEngine;

/// <summary>
/// Draws a SessionTimeline as one long bar: green = focused, red = distracted, blue = break.
/// Each segment is a child Image stretched between two anchor fractions of the bar.
/// </summary>
public class TimelineView : MonoBehaviour
{
    [SerializeField] private RectTransform _bar;
    [SerializeField] private TMP_Text _startLabel;
    [SerializeField] private TMP_Text _endLabel;
    [SerializeField] private TMP_Text _summaryText;

    [Header("Colors")]
    [SerializeField] private Color _focusedColor = new Color(0.30f, 0.78f, 0.40f);
    [SerializeField] private Color _distractedColor = new Color(0.90f, 0.25f, 0.25f);
    [SerializeField] private Color _breakColor = new Color(0.55f, 0.65f, 0.80f);

    public void Show(SessionTimeline timeline)
    {
        if (_bar == null || timeline == null) return;

        // Clear the previous drawing (this view is redrawn after every cycle).
        for (int i = _bar.childCount - 1; i >= 0; i--)
            Destroy(_bar.GetChild(i).gameObject);

        float total = timeline.TotalSeconds;
        if (total <= 0f) return;

        foreach (TimelineSegment seg in timeline.Segments)
        {
            var go = new GameObject("Segment", typeof(RectTransform), typeof(CanvasRenderer), typeof(UnityEngine.UI.Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(_bar, false);
            rt.anchorMin = new Vector2(seg.start / total, 0f);
            rt.anchorMax = new Vector2(seg.End / total, 1f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            go.GetComponent<UnityEngine.UI.Image>().color = ColorFor(seg.state);
        }

        if (_startLabel != null) _startLabel.text = "0:00";
        if (_endLabel != null) _endLabel.text = Format(total);

        if (_summaryText != null)
        {
            float focused = timeline.TotalFor(TimelineState.Focused);
            float distracted = timeline.TotalFor(TimelineState.Distracted);
            float onBreak = timeline.TotalFor(TimelineState.Break);
            float working = focused + distracted; // breaks don't count for or against you

            int percent = working > 0f ? Mathf.RoundToInt(focused / working * 100f) : 100;

            string text =
                $"<color=#{ColorUtility.ToHtmlStringRGB(_focusedColor)}>Focused {Format(focused)}</color> ({percent}%)   " +
                $"<color=#{ColorUtility.ToHtmlStringRGB(_distractedColor)}>Distracted {Format(distracted)}</color>";

            // Second line: breaks and the longest distraction.
            string second = "";
            if (onBreak > 0f)
                second += $"<color=#{ColorUtility.ToHtmlStringRGB(_breakColor)}>Breaks {Format(onBreak)}</color>";

            float longest = timeline.LongestStretch(TimelineState.Distracted);
            if (longest >= 1f)
                second += (second.Length > 0 ? "   " : "") + $"Longest distraction: {Format(longest)}";

            if (second.Length > 0)
                text += "\n" + second;

            _summaryText.text = text;
        }
    }

    private Color ColorFor(TimelineState state)
    {
        switch (state)
        {
            case TimelineState.Distracted: return _distractedColor;
            case TimelineState.Break: return _breakColor;
            default: return _focusedColor;
        }
    }

    private static string Format(float seconds)
    {
        int total = Mathf.RoundToInt(seconds);
        return $"{total / 60}:{total % 60:00}";
    }
}
