using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Turns a running session into a SessionRecord and saves it every few seconds,
/// so a session that is closed halfway is recorded too.
/// The focus data comes from SessionTimeline, so it's the same as the player sees on the results screen.
/// </summary>
public class SessionRecorder : MonoBehaviour
{
    private const string TimeFormat = "yyyy-MM-dd HH:mm:ss";

    private const string StatusRunning = "in progress";
    private const string StatusFinished = "finished";
    private const string StatusQuit = "quit early";

    [SerializeField] private SessionTimeline timeline;
    [SerializeField] private SetupMenu setupMenu;
    [SerializeField] private ProcrastinationMonitor monitor;
    [SerializeField] private EnemyHorde enemyHorde;
    [SerializeField] private TelemetryUploader uploader;

    [Tooltip("Seconds between saves.")]
    [SerializeField, Min(1f)] private float saveInterval = 15f;

    // One for every timeline segment: what the timeline itself doesn't know.
    private readonly List<SegmentInfo> segmentInfos = new List<SegmentInfo>();

    // Null while nothing is recorded. NonSerialized, because Unity would turn null into an empty record
    // when scripts are recompiled during Play mode, and that was saved as a session.
    [NonSerialized] private SessionRecord record;

    private DateTime lastRecordedAt;
    private float lastTotalSeconds;
    private float nextSaveTime;
    private bool isFinished;

    private void OnEnable()
    {
        timeline.Started += HandleStarted;
        setupMenu.OnSessionComplete += HandleFinished;
        SetupMenu.OnBreakStarted += HandleBreakStarted;
        enemyHorde.BossDefeated += HandleBossDefeated;
    }

    private void OnDisable()
    {
        timeline.Started -= HandleStarted;
        setupMenu.OnSessionComplete -= HandleFinished;
        SetupMenu.OnBreakStarted -= HandleBreakStarted;
        enemyHorde.BossDefeated -= HandleBossDefeated;

        // Back to the menu, or the game is closed.
        if (record != null && !isFinished)
        {
            // After "another cycle" the plan was already done, so stopping then isn't early.
            Save(GetCompletedCycles() >= record.plannedCycles ? StatusFinished : StatusQuit);
        }

        record = null;
    }

    // LateUpdate, so the timeline has already recorded this frame.
    private void LateUpdate()
    {
        if (record == null || timeline.TotalSeconds <= lastTotalSeconds) return;

        ReadTimeline();
        isFinished = false; // "another cycle" continues a finished session

        if (Time.realtimeSinceStartup >= nextSaveTime) Save(StatusRunning);
    }

    private void ReadTimeline()
    {
        float step = timeline.TotalSeconds - lastTotalSeconds;
        if (step <= 0f) return;

        lastTotalSeconds = timeline.TotalSeconds;
        lastRecordedAt = DateTime.Now;
        UpdateSegmentInfo(step);
    }

    private void HandleStarted()
    {
        record = null;

        if (!TelemetryPlayer.HasAgreed) return;

        DateTime now = DateTime.Now;
        segmentInfos.Clear();
        lastTotalSeconds = 0f;
        lastRecordedAt = now;
        isFinished = false;

        record = new SessionRecord
        {
            sessionId = Guid.NewGuid().ToString("N"),
            playerCode = TelemetryPlayer.Code,
            installId = TelemetryPlayer.InstallId,
            gameVersion = Application.version,
            isTest = Application.isEditor || setupMenu.testing,
            startedAt = FormatTime(now),
            utcOffset = "UTC" + now.ToString("zzz", System.Globalization.CultureInfo.InvariantCulture),
            focusMinutes = SetupMenu.SelectedMinutes,
            breakMinutes = SetupMenu.BreakMinutes,
            plannedCycles = SetupMenu.TotalCycles
        };

        AddChoices();
        nextSaveTime = 0f; // the first save is in the next LateUpdate, when SetupMenu is ready too
    }

    private void AddChoices()
    {
        PlayerHero hero = FindFirstObjectByType<PlayerHero>();
        if (hero != null && hero.heroType != null) record.hero = hero.heroType.name;

        if (DuckArmyManager.Instance == null) return;

        PlayerProgress progress = DuckArmyManager.Instance.Progress;

        if (progress.SelectedLevel != null) record.level = progress.SelectedLevel.DisplayName;
        record.hat = progress.EquippedHat != null ? progress.EquippedHat.DisplayName : "None";

        foreach (DuckSoldierType duck in progress.Army)
        {
            record.ducks.Add(duck.DisplayName);
        }
    }

    private void HandleBossDefeated(int xp)
    {
        if (record != null) record.bossesBeaten++;
    }

    private void HandleBreakStarted()
    {
        if (record == null) return;

        ReadTimeline();
        Save(StatusRunning);
        uploader.SendNow();
    }

    private void HandleFinished()
    {
        if (record == null) return;

        // First the part of this frame that LateUpdate hasn't seen, or it would look like a new cycle.
        ReadTimeline();
        isFinished = true;
        Save(StatusFinished);
        uploader.SendNow();
    }

    private void UpdateSegmentInfo(float seconds)
    {
        while (segmentInfos.Count < timeline.Segments.Count)
        {
            segmentInfos.Add(new SegmentInfo { Cycle = SetupMenu.CurrentCycle });
        }

        int last = timeline.Segments.Count - 1;

        if (timeline.Segments[last].state == TimelineState.Distracted)
        {
            segmentInfos[last].AddReason(GetReason(), seconds);
        }
    }

    // An app counts before the face, like in AttentionReminder: you look away from the game to use it.
    private DistractionReason GetReason()
    {
        if (monitor.AppScore > 0f)
        {
            return monitor.SystemDiagnostics.currentDistractionIsWebsite ? DistractionReason.Website : DistractionReason.App;
        }

        return monitor.IsFaceVisible ? DistractionReason.LookingAway : DistractionReason.NoFace;
    }

    private void Save(string status)
    {
        nextSaveTime = Time.realtimeSinceStartup + saveInterval;

        float focused = timeline.TotalFor(TimelineState.Focused);
        float distracted = timeline.TotalFor(TimelineState.Distracted);
        float working = focused + distracted;

        record.revision++;
        record.status = status;
        record.endedAt = FormatTime(lastRecordedAt);
        record.completedCycles = GetCompletedCycles();
        record.focusedSeconds = Round(focused);
        record.distractedSeconds = Round(distracted);
        record.breakSeconds = Round(timeline.TotalFor(TimelineState.Break));
        record.focusPercent = working > 0f ? Round(focused / working * 100f) : 0.0;
        record.longestFocusSeconds = Round(timeline.LongestStretch(TimelineState.Focused));
        record.hordesReached = enemyHorde.HordeNumber;
        AddDistractions();

        SessionStore.Save(record);
    }

    // During a break, and when the session is finished, the current cycle is already done.
    private int GetCompletedCycles()
    {
        bool isCycleDone = SetupMenu.IsOnBreak || isFinished;
        return isCycleDone ? SetupMenu.CurrentCycle : SetupMenu.CurrentCycle - 1;
    }

    private void AddDistractions()
    {
        record.distractions.Clear();

        for (int i = 0; i < segmentInfos.Count; i++)
        {
            TimelineSegment segment = timeline.Segments[i];
            if (segment.state != TimelineState.Distracted) continue;

            record.distractions.Add(new DistractionRecord
            {
                startedAt = FormatTime(segment.startedAt),
                minutesIntoSession = Round(segment.start / 60f),
                cycle = segmentInfos[i].Cycle,
                seconds = Round(segment.duration),
                reason = GetReasonText(segmentInfos[i].MainReason)
            });
        }

        record.distractionCount = record.distractions.Count;
    }

    private static string GetReasonText(DistractionReason reason)
    {
        return reason switch
        {
            DistractionReason.App => "unapproved app",
            DistractionReason.Website => "blocked website",
            DistractionReason.LookingAway => "looking away",
            _ => "no face seen"
        };
    }

    // InvariantCulture, because some languages would write the time as 13.30 instead of 13:30.
    private static string FormatTime(DateTime time)
    {
        return time.ToString(TimeFormat, System.Globalization.CultureInfo.InvariantCulture);
    }

    private static double Round(float value)
    {
        return Math.Round(value, 1);
    }

    private enum DistractionReason
    {
        NoFace,
        LookingAway,
        App,
        Website
    }

    private sealed class SegmentInfo
    {
        private readonly float[] secondsPerReason = new float[4];

        public int Cycle { get; set; }

        /// <summary>The reason that lasted longest.</summary>
        public DistractionReason MainReason
        {
            get
            {
                int best = 0;

                for (int i = 1; i < secondsPerReason.Length; i++)
                {
                    if (secondsPerReason[i] > secondsPerReason[best]) best = i;
                }

                return (DistractionReason)best;
            }
        }

        public void AddReason(DistractionReason reason, float seconds)
        {
            secondsPerReason[(int)reason] += seconds;
        }
    }
}
