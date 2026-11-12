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

    // Focus time comes in blocks of 12 minutes.
    // Every block adds 3 minutes of break (12 -> 3, 24 -> 6, 36 -> 9 ...).
    private const int MinutesPerBlock = 12;
    private const int BreakMinutesPerBlock = 3;

    // Mission information accessible to other scripts.
    public static int SelectedMinutes = MinutesPerBlock;
    public static int BreakMinutes = BreakMinutesPerBlock;
    public static float PlannedDurationSeconds = MinutesPerBlock * 60f;
    public static float BreakDurationSeconds = BreakMinutesPerBlock * 60f;

    // Break state, so other scripts can pause their focus checks.
    public static bool IsOnBreak;
    public static event Action OnBreakStarted;
    public static event Action OnBreakEnded;

    public bool testing;
    public Image buttonImage;

    private readonly List<Toggle> _toggles = new List<Toggle>();

    private int _selectedMinutes = MinutesPerBlock;
    private int _breakMinutes = BreakMinutesPerBlock;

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

        // Save the selected duration and break.
        SelectedMinutes = _selectedMinutes;
        BreakMinutes = _breakMinutes;
        PlannedDurationSeconds = SelectedMinutes * 60f;
        BreakDurationSeconds = BreakMinutes * 60f;

        if (testing)
            PlannedDurationSeconds = 90f;

        CombatManager combatManager = GameObject.Find("CombatManager").GetComponent<CombatManager>();
            
        combatManager.combatDuration = PlannedDurationSeconds;
        combatManager.StartCombat();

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
    }

    private void HandleTimerComplete()
    {
        if (!IsOnBreak)
        {
            // Focus finished -> break starts.
            IsOnBreak = true;
            OnBreakStarted?.Invoke();
            _timer.StartTimer(BreakDurationSeconds);
        }
        else
        {
            // Break finished -> next focus session starts.
            // Delete the StartTimer line below if you only want one focus + one break.
            IsOnBreak = false;
            OnBreakEnded?.Invoke();
            _timer.StartTimer(PlannedDurationSeconds);
        }
    }

    private void OnDestroy()
    {
        if (_confirmButton != null)
            _confirmButton.onClick.RemoveListener(OnConfirm);

        if (_timerDropdown != null)
            _timerDropdown.onValueChanged.RemoveListener(OnTimeChanged);

        if (_timer != null)
            _timer.OnTimerComplete -= HandleTimerComplete;
    }

    public void testToggle()
    {
        testing = !testing;
        buttonImage.color = testing ? Color.green : Color.red;
    }
}