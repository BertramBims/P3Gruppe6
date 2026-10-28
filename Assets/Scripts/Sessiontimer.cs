using System;
using System.Collections;
using UnityEngine;
using TMPro;

public class SessionTimer : MonoBehaviour
{
    [Header("UI")]
    public TMP_Text timerText;

    public event Action OnTimerComplete;

    private float remainingSeconds;
    private bool isRunning;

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
}
