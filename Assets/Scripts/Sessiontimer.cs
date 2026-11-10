using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class SessionTimer : MonoBehaviour
{
    [Header("UI")]
    public TMP_Text timerText;

    public event Action OnTimerComplete;

    private float remainingSeconds;
    private bool isRunning;

    public GameObject pausePanel;

    private void Start()
    {
        
    }

    public void StartTimer(float seconds)
    {
        remainingSeconds = seconds;
        isRunning = true;
        StartCoroutine(Tick());
    }

    private IEnumerator Tick()
    {
        while (remainingSeconds > 0)
        {
            UpdateDisplay();
            remainingSeconds -= Time.deltaTime;
            yield return null;
        }

        remainingSeconds = 0f;
        isRunning = false;
        UpdateDisplay();
        OnTimerComplete?.Invoke();
    }

    private void UpdateDisplay()
    {
        if (timerText == null) return;

        int totalSeconds = Mathf.CeilToInt(remainingSeconds);
        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;
        timerText.text = $"{minutes:00}:{seconds:00}"; // "25:00"
    }

    public void PauseGame(InputAction.CallbackContext ctx)
    {
        if (!isRunning) return;

        if (ctx.performed)
        {
            if (pausePanel.activeInHierarchy == true)
            {
                Time.timeScale = 1.0f;
                pausePanel.SetActive(false);
            }
            else
            {
                Time.timeScale = 0f;
                pausePanel.SetActive(true);
            }
        }
    }
}
