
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
    [SerializeField] private TMP_Dropdown _starDropdown;
    [SerializeField] private TMP_Text _starLabel;
    [SerializeField] private TMP_Text _durationText;

    // Mission information accessible to other scripts.
    public static int SelectedStars = 1;
    public static float PlannedDurationSeconds = 1200f;

    public bool testing;
    public Image buttonImage;

    private readonly List<Toggle> _toggles = new List<Toggle>();

    private int _selectedStars = 1;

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

        // Connect the star buttons.
        if (_starDropdown != null)
        {
            _starDropdown.onValueChanged.AddListener(
                delegate { SelectStars(_starDropdown); }
            );
        }

        // Connect the Confirm button.
        if (_confirmButton != null)
            _confirmButton.onClick.AddListener(OnConfirm);
        else
            Debug.LogError("Confirm Button is not assigned!");
    }

    private void SelectStars(TMP_Dropdown change)
    {
        _selectedStars = Mathf.Clamp(change.value + 1, 1, 5);

        int minutes = _selectedStars * 20;

        if (_starLabel != null)
        {
            _starLabel.text =
                new string('★', _selectedStars) +
                " - " + _selectedStars + " Star Mission";
        }

        if (_durationText != null)
        {
            _durationText.text =
                "Focus time: " + minutes + " minutes";
        }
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



        // Save the selected duration.
        SelectedStars = _selectedStars;
        PlannedDurationSeconds = SelectedStars * 20f * 60f;

        if (testing == true)
            PlannedDurationSeconds = 90f;

        GetComponent<SessionTimer>().StartTimer(PlannedDurationSeconds);

        Debug.Log("Selected apps: " + verified.Count);
        Debug.Log("Selected stars: " + SelectedStars);
        Debug.Log(
            "Planned duration: " +
            PlannedDurationSeconds / 60f + " minutes"
        );

        // Resume gameplay and close the menu.
        Time.timeScale = 1f;
        //gameObject.SetActive(false);

        for (int i = 0; i < _objectsToDisable.Length; i++)
        {
            _objectsToDisable[i].SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if (_confirmButton != null)
            _confirmButton.onClick.RemoveListener(OnConfirm);
    }

    public void testToggle()
    {
        if (!testing)
        {
            testing = true;
            buttonImage.color = Color.green;
        } else
        {
            testing = false;
            buttonImage.color = Color.red;
        }
    }
}
