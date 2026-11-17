using System;
using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Asks the player to look straight at the screen for a few seconds and stores that pose as the
/// "not distracted" baseline. Runs after the setup menu's Confirm and can be re-run from the pause panel.
/// </summary>
public class AttentionCalibrator : MonoBehaviour
{
    [SerializeField] private AttentionFaceLandmarkerRunner _faceRunner;
    [SerializeField] private GameObject _panel;
    [SerializeField] private TMP_Text _text;
    [SerializeField, Min(1f)] private float _duration = 5f;
    [SerializeField] private int _maxAttempts = 3;

    public bool IsRunning { get; private set; }

    /// <summary>Runs the calibration, then calls onDone (also when it has to be skipped).</summary>
    public void Run(Action onDone)
    {
        if (IsRunning) return;

        if (_faceRunner == null)
        {
            // No camera tracking in this scene: nothing to calibrate.
            onDone?.Invoke();
            return;
        }

        StartCoroutine(CalibrationRoutine(onDone));
    }

    // Hooked to the "Recalibrate" button in the pause panel.
    public void Recalibrate()
    {
        Time.timeScale = 1f;
        Run(null);
    }

    private IEnumerator CalibrationRoutine(Action onDone)
    {
        IsRunning = true;
        if (_panel != null) _panel.SetActive(true);

        bool success = false;

        for (int attempt = 1; attempt <= _maxAttempts && !success; attempt++)
        {
            SetText("Look straight at the screen\nand stay still");
            yield return new WaitForSecondsRealtime(1.5f);

            _faceRunner.BeginCalibrationCapture();

            float remaining = _duration;
            while (remaining > 0f)
            {
                SetText("Look straight at the screen\n" + Mathf.CeilToInt(remaining));
                remaining -= Time.unscaledDeltaTime;
                yield return null;
            }

            success = _faceRunner.EndCalibrationCapture();

            if (!success && attempt < _maxAttempts)
            {
                SetText("Couldn't get a clear reading.\nMake sure your face is visible. Trying again...");
                yield return new WaitForSecondsRealtime(2f);
            }
        }

        if (success)
        {
            SetText("Calibrated!");
        }
        else
        {
            SetText("Calibration failed.\nUsing default settings.");
            Debug.LogWarning("AttentionCalibrator: calibration failed, using default thresholds.");
        }

        yield return new WaitForSecondsRealtime(1f);

        if (_panel != null) _panel.SetActive(false);
        IsRunning = false;
        onDone?.Invoke();
    }

    private void SetText(string message)
    {
        if (_text != null) _text.text = message;
    }
}
