using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class SetupMenu : MonoBehaviour
{
    [Header("Existing Menu")]
    [SerializeField] private Diagnostics _diagnostics;
    [SerializeField] private GameObject _checkboxPrefab;
    [SerializeField] private Transform _listParent;
    [SerializeField] private Button _confirmButton;
    [SerializeField] private GameObject[] _objectsToDisable;

    [Header("Mission Setup")]
    [SerializeField] private TMP_Dropdown _timerDropdown;
    [SerializeField] private TMP_Text _durationText;
    [SerializeField] private TMP_Text _breakText;

    [Header("Websites")]
    [Tooltip("Comma-separated sites the player allows, e.g. \"Google Docs, Moodle, ChatGPT\". " +
             "Matched case-insensitively against the TAB TITLE (not the URL), so use words that appear in the title.")]
    [SerializeField] private TMP_InputField _approvedSitesInput;
    private const string ApprovedSitesPrefsKey = "ApprovedSites";

    [Header("Calibration")]
    [Tooltip("Optional. If assigned, the face is calibrated after Confirm and before the session starts.")]
    [SerializeField] private AttentionCalibrator _calibrator;

    [Header("Timeline")]
    [Tooltip("Records focused/distracted/break time for the session-done overview.")]
    [SerializeField] private SessionTimeline _timeline;

    [Header("Cycles")]
    [Tooltip("Whole-number slider: how many focus + break cycles to do.")]
    [SerializeField] private Slider _cycleSlider;
    [SerializeField] private TMP_Text _cycleText;
    [SerializeField] private int _maxCycles = 8;

    // Focus time comes in blocks of 12 minutes.
    // Every block adds 3 minutes of break (12 -> 3, 24 -> 6, 36 -> 9 ...).
    private const int MinutesPerBlock = 12;
    private const int BreakMinutesPerBlock = 3;

    // Mission information accessible to other scripts.
    public static int SelectedMinutes = MinutesPerBlock;
    public static int BreakMinutes = BreakMinutesPerBlock;
    public static float PlannedDurationSeconds = MinutesPerBlock * 60f;
    public static float BreakDurationSeconds = BreakMinutesPerBlock * 60f;

    // Cycle information. One cycle = one focus block (+ a break before the next one).
    public static int TotalCycles = 1;
    public static int CurrentCycle = 1;

    // Break state, so other scripts can pause their focus checks.
    public static bool IsOnBreak;
    public static event Action OnBreakStarted;
    public static event Action OnBreakEnded;

    // Fired once, after the LAST focus block of the session ends (no break follows).
    public event Action OnSessionComplete;

    public bool testing;
    public Image buttonImage;

    private readonly List<Toggle> _toggles = new List<Toggle>();

    private int _selectedMinutes = MinutesPerBlock;
    private int _breakMinutes = BreakMinutesPerBlock;
    private int _cycles = 1;

    private CombatManager _combatManager;

    private SessionTimer _timer;

    private void Start()
    {
        // Pause the game while the setup menu is open.
        Time.timeScale = 0f;

        // Load the running apps.
        if (_diagnostics != null &&
            _checkboxPrefab != null &&
            _listParent != null)
        {
            string[] apps = _diagnostics.GetAllRunningProcesses();

            foreach (string app in apps)
            {
                GameObject checkbox =
                    Instantiate(_checkboxPrefab, _listParent);

                Toggle toggle = checkbox.GetComponent<Toggle>();

                if (toggle == null)
                {
                    Debug.LogError(
                        "Checkbox prefab needs a Toggle component."
                    );

                    Destroy(checkbox);
                    continue;
                }

                TMP_Text label =
                    checkbox.GetComponentInChildren<TMP_Text>();

                if (label != null)
                    label.text = app;

                _toggles.Add(toggle);
            }
        }
        else
        {
            Debug.LogError(
                "Assign Diagnostics, Checkbox Prefab, and List Parent."
            );
        }

        // Fill the dropdown: 12, 24, 36, ... minutes.
        if (_timerDropdown != null)
        {
            _timerDropdown.ClearOptions();

            List<string> options = new List<string>();
            for (int i = 1; i <= 8; i++) // up to 96 minutes; change as needed
                options.Add((i * MinutesPerBlock) + " min");

            _timerDropdown.AddOptions(options);
            _timerDropdown.onValueChanged.AddListener(OnTimeChanged);
            OnTimeChanged(_timerDropdown.value); // show the initial value
        }

        // Remember the websites from last time.
        if (_approvedSitesInput != null)
            _approvedSitesInput.text = PlayerPrefs.GetString(ApprovedSitesPrefsKey, "");

        // Cycle slider: 1 .. _maxCycles, whole numbers.
        if (_cycleSlider != null)
        {
            _cycleSlider.wholeNumbers = true;
            _cycleSlider.minValue = 1;
            _cycleSlider.maxValue = _maxCycles;
            _cycleSlider.value = 1;
            _cycleSlider.onValueChanged.AddListener(OnCyclesChanged);
            OnCyclesChanged(_cycleSlider.value);
        }

        // Connect the Confirm button.
        if (_confirmButton != null)
            _confirmButton.onClick.AddListener(OnConfirm);
        else
            Debug.LogError("Confirm Button is not assigned!");
    }

    // Called when the dropdown changes (receives the selected index).
    private void OnTimeChanged(int dropdownIndex)
    {
        int blocks = dropdownIndex + 1;

        _selectedMinutes = blocks * MinutesPerBlock;
        _breakMinutes = blocks * BreakMinutesPerBlock;

        if (_durationText != null)
            _durationText.text = "Focus time: " + _selectedMinutes + " minutes";

        if (_breakText != null)
            _breakText.text = "Break: " + _breakMinutes + " minutes";

        UpdateCycleText();
    }

    private void OnCyclesChanged(float value)
    {
        _cycles = Mathf.RoundToInt(value);
        UpdateCycleText();
    }

    private void UpdateCycleText()
    {
        if (_cycleText == null) return;

        // Breaks only sit BETWEEN cycles, so there is one fewer than cycles.
        int total = _cycles * _selectedMinutes + (_cycles - 1) * _breakMinutes;
        _cycleText.text = "Cycles: " + _cycles + "  (total " + total + " min)";
    }

    private void OnConfirm()
    {
        Debug.Log("CONFIRM BUTTON PRESSED!");

        // Collect the selected apps.
        List<string> verified = new List<string>();

        foreach (Toggle toggle in _toggles)
        {
            if (toggle != null && toggle.isOn)
            {
                TMP_Text label =
                    toggle.GetComponentInChildren<TMP_Text>();

                if (label != null)
                    verified.Add(label.text);
            }
        }

        // Save the selected apps.
        if (_diagnostics != null)
            _diagnostics.SetVerifiedApps(verified);

        // Save the approved websites (and remember them for next session).
        if (_approvedSitesInput != null)
        {
            string sites = _approvedSitesInput.text;
            PlayerPrefs.SetString(ApprovedSitesPrefsKey, sites);

            if (_diagnostics != null)
                _diagnostics.SetApprovedSites(sites.Split(','));
        }

        // Save the selected duration and break.
        SelectedMinutes = _selectedMinutes;
        BreakMinutes = _breakMinutes;
        PlannedDurationSeconds = SelectedMinutes * 60f;
        BreakDurationSeconds = BreakMinutes * 60f;

        if (testing)
            PlannedDurationSeconds = 90f;

        TotalCycles = _cycles;
        CurrentCycle = 1;

        Debug.Log("Selected apps: " + verified.Count);
        Debug.Log(
            "Planned duration: " +
            PlannedDurationSeconds / 60f + " minutes"
        );
        Debug.Log("Break: " + BreakMinutes + " minutes");

        // Resume gameplay and close the menu.
        Time.timeScale = 1f;

        for (int i = 0; i < _objectsToDisable.Length; i++)
        {
            if (_objectsToDisable[i] != null)
                _objectsToDisable[i].SetActive(false);
        }

        // Calibrate the face tracking first; the battle and timer start once it is done.
        if (_calibrator != null)
            _calibrator.Run(BeginSession);
        else
            BeginSession();
    }

    private void BeginSession()
    {
        _combatManager = GameObject.Find("CombatManager").GetComponent<CombatManager>();
        StartFocusBlock();

        if (_timeline != null)
            _timeline.Begin();

        // Start the focus timer and listen for when it finishes.
        _timer = GetComponent<SessionTimer>();
        if (_timer != null)
        {
            IsOnBreak = false;
            _timer.OnTimerComplete -= HandleTimerComplete; // avoid double subscribing
            _timer.OnTimerComplete += HandleTimerComplete;
            _timer.StartTimer(PlannedDurationSeconds);
        }
        else
        {
            Debug.LogError("No SessionTimer on this GameObject!");
        }
    }

    private void StartFocusBlock()
    {
        if (_combatManager == null) return;

        _combatManager.combatDuration = PlannedDurationSeconds;
        _combatManager.StartCombat();
    }

    private void HandleTimerComplete()
    {
        if (!IsOnBreak)
        {
            // A focus block just finished.
            if (CurrentCycle >= TotalCycles)
            {
                // That was the last cycle: the session is over, no break.
                OnSessionComplete?.Invoke();
                return;
            }

            StartBreak();
        }
        else
        {
            // Break finished -> next focus block starts.
            IsOnBreak = false;
            CurrentCycle++;
            OnBreakEnded?.Invoke();
            StartFocusBlock();
            _timer.StartTimer(PlannedDurationSeconds);
        }
    }

    private void StartBreak()
    {
        IsOnBreak = true;
        if (_combatManager != null) _combatManager.PauseForBreak();
        OnBreakStarted?.Invoke();
        _timer.StartTimer(BreakDurationSeconds);
    }

    /// <summary>
    /// Called from the session-done menu: adds one more cycle.
    /// A break comes first, then the new focus block.
    /// </summary>
    public void ExtendSession()
    {
        TotalCycles++;
        StartBreak();
    }

    private void OnDestroy()
    {
        if (_confirmButton != null)
            _confirmButton.onClick.RemoveListener(OnConfirm);

        if (_timerDropdown != null)
            _timerDropdown.onValueChanged.RemoveListener(OnTimeChanged);

        if (_cycleSlider != null)
            _cycleSlider.onValueChanged.RemoveListener(OnCyclesChanged);

        if (_timer != null)
            _timer.OnTimerComplete -= HandleTimerComplete;
    }

    public void testToggle()
    {
        testing = !testing;
        buttonImage.color = testing ? Color.green : Color.red;
    }
}