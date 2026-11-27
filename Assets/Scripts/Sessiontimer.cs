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

    public float RemainingSeconds => remainingSeconds;
    public bool IsRunning => isRunning;

    public GameObject pausePanel;

    public void StartTimer(float seconds)
    {
        // Make sure an old countdown can never run next to the new one.
        StopAllCoroutines();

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
        if (pausePanel == null) return;

        if (ctx.performed)
        {
            if (pausePanel.activeInHierarchy)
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