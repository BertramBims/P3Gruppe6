using System.Collections.Generic;
using UnityEngine;

public enum TimelineState
{
    Focused,
    Distracted,
    Break
}

[System.Serializable]
public struct TimelineSegment
{
    public TimelineState state;
    public float start;     // seconds since the session began (pauses and the done-menu don't count)
    public float duration;
    public System.DateTime startedAt; // the real clock, so pauses do count
    public float End => start + duration;
}

/// <summary>
/// Records, moment to moment, whether the player was focused, distracted or on a break,
/// so the session-done menu can draw an overview afterwards.
/// </summary>
public class SessionTimeline : MonoBehaviour
{
    [Tooltip("Found automatically if left empty.")]
    [SerializeField] private CombatManager _combatManager;

    private readonly List<TimelineSegment> _segments = new List<TimelineSegment>();
    private bool _recording;
    private float _elapsed;

    public event System.Action Started;

    public IReadOnlyList<TimelineSegment> Segments => _segments;
    public float TotalSeconds => _elapsed;

    /// <summary>Starts a brand new recording (the start of a session).</summary>
    public void Begin()
    {
        _segments.Clear();
        _elapsed = 0f;
        _recording = true;
        Started?.Invoke();
    }

    /// <summary>Stops recording, e.g. while the session-done menu is open.</summary>
    public void Stop() => _recording = false;

    /// <summary>Keeps recording after Stop, appending to what was recorded so far.</summary>
    public void Resume() => _recording = true;

    private void Update()
    {
        // Time.deltaTime is 0 while the game is paused, so paused time isn't recorded.
        if (!_recording || Time.deltaTime <= 0f) return;

        if (_combatManager == null)
            _combatManager = FindFirstObjectByType<CombatManager>();

        TimelineState state;
        if (SetupMenu.IsOnBreak)
            state = TimelineState.Break;
        else if (_combatManager != null && _combatManager.IsDistracted)
            state = TimelineState.Distracted;
        else
            state = TimelineState.Focused;

        Add(state, Time.deltaTime);
    }

    public void Add(TimelineState state, float seconds)
    {
        int last = _segments.Count - 1;

        if (last >= 0 && _segments[last].state == state)
        {
            // Same state as a moment ago: just make the last segment longer.
            TimelineSegment seg = _segments[last];
            seg.duration += seconds;
            _segments[last] = seg;
        }
        else
        {
            _segments.Add(new TimelineSegment { state = state, start = _elapsed, duration = seconds, startedAt = System.DateTime.Now });
        }

        _elapsed += seconds;
    }

    public float TotalFor(TimelineState state)
    {
        float total = 0f;
        foreach (TimelineSegment seg in _segments)
            if (seg.state == state) total += seg.duration;
        return total;
    }

    public float LongestStretch(TimelineState state)
    {
        float longest = 0f;
        foreach (TimelineSegment seg in _segments)
            if (seg.state == state && seg.duration > longest) longest = seg.duration;
        return longest;
    }
}
