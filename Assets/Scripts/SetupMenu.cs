using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class SetupMenu : MonoBehaviour
{
    [SerializeField] private Diagnostics _diagnostics;
    [SerializeField] private GameObject _checkboxPrefab;
    [SerializeField] private Transform _listParent;
    [SerializeField] private Button _confirmButton;

    private List<Toggle> _toggles = new List<Toggle>();

    private void Start()
    {
        Time.timeScale = 0f; // Pause the game while in setup menu
        // Build the list of running apps
        string[] apps = _diagnostics.GetAllRunningProcesses();
        foreach (string app in apps)
        {
            var toggle = Instantiate(_checkboxPrefab, _listParent).GetComponent<Toggle>();
            toggle.GetComponentInChildren<TextMeshProUGUI>().text = app;
            _toggles.Add(toggle);
        }
        
        _confirmButton.onClick.AddListener(OnConfirm);
    }

    void OnConfirm()
    {
        // Collect the checked apps
        List<string> verified = new List<string>();
        foreach (var toggle in _toggles)
        {
            if (toggle.isOn)
                verified.Add(toggle.GetComponentInChildren<TextMeshProUGUI>().text);
        }

        _diagnostics.SetVerifiedApps(verified);
        Time.timeScale = 1f; // Resume the game
        gameObject.SetActive(false); // hide the menu, start the session
    }
}
