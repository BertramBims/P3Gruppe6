using UnityEngine;

/// <summary>
/// Plays a countdown sound in the last seconds of a focus block, to warn the player that a break is coming.
/// It only plays when a break actually follows (not at the end of the last cycle).
/// Put it next to SetupMenu and SessionTimer (the Canvas).
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class BreakCountdown : MonoBehaviour
{
    [SerializeField] private SessionTimer _timer;
    [SerializeField] private AudioClip _countdownClip;

    [Tooltip("Seconds before the break the sound starts. The 'Break Countdown 10sec' clip counts down for 10 s, " +
             "hits at exactly 10 s, then has a tail that plays into the break. 0 = use the whole clip's length.")]
    [SerializeField, Min(0f)] private float _startSecondsBefore = 10f;

    private AudioSource _source;
    private bool _playedThisBlock;
    private bool _pausedByGame;

    private void Awake()
    {
        _source = GetComponent<AudioSource>();
        _source.playOnAwake = false;
        _source.loop = false;
        _source.clip = _countdownClip;

        if (_timer == null) _timer = GetComponent<SessionTimer>();
    }

    private void OnEnable()
    {
        SetupMenu.OnBreakStarted += HandleBreakStarted;
        SetupMenu.OnBreakEnded += HandleBreakEnded;
    }

    private void OnDisable()
    {
        SetupMenu.OnBreakStarted -= HandleBreakStarted;
        SetupMenu.OnBreakEnded -= HandleBreakEnded;
    }

    private void Update()
    {
        if (_timer == null || _countdownClip == null) return;

        HandleGamePause();

        // Only during a focus block that a break follows.
        bool breakComesNext = _timer.IsRunning &&
                              !SetupMenu.IsOnBreak &&
                              SetupMenu.CurrentCycle < SetupMenu.TotalCycles;

        if (!breakComesNext)
        {
            // E.g. the session ended or was restarted: never let a stale countdown keep playing.
            if (_source.isPlaying && !SetupMenu.IsOnBreak) _source.Stop();
            return;
        }

        float lead = _startSecondsBefore > 0f ? _startSecondsBefore : _countdownClip.length;

        if (!_playedThisBlock && _timer.RemainingSeconds <= lead && _timer.RemainingSeconds > 0f)
        {
            // If we're a little late (e.g. a frame hitch), skip into the clip so it stays in sync with the break.
            float offset = Mathf.Clamp(lead - _timer.RemainingSeconds, 0f, _countdownClip.length - 0.01f);
            _source.time = offset;
            _source.Play();
            _playedThisBlock = true;
        }
    }

    // The game pauses with Time.timeScale = 0 (Escape menu). The timer freezes, so the sound should too.
    private void HandleGamePause()
    {
        bool paused = Time.timeScale == 0f;

        if (paused && _source.isPlaying)
        {
            _source.Pause();
            _pausedByGame = true;
        }
        else if (!paused && _pausedByGame)
        {
            _source.UnPause();
            _pausedByGame = false;
        }
    }

    private void HandleBreakStarted()
    {
        // Let the clip finish naturally; just get ready for the next focus block.
        _playedThisBlock = false;
    }

    private void HandleBreakEnded()
    {
        _playedThisBlock = false;
    }
}
