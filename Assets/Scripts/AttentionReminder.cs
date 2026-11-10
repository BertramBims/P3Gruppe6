
using TMPro;
using UnityEngine;

public class AttentionReminder : MonoBehaviour
{
    [Header("References")]
    public AttentionFaceLandmarkerRunner faceRunner;
    public TMP_Text reminderText;
    public AudioClip quackSound;

    [Header("Detection Settings")]
    [Range(0f, 1f)]
    public float lookingDownThreshold = 0.75f;

    [Range(0f, 1f)]
    public float headTurnThreshold = 0.75f;

    public float secondsBeforeReminder = 8f;
    public float secondsToRegainFocus = 2f;
    public float reminderDuration = 5f;

    private float awayTimer;
    private float focusedTimer;
    private float reminderTimer;
    private bool reminderShown;

    public TMP_Text sensitivityText;

    private void Start()
    {
        HideReminder();
    }

    private void Update()
    {
        if (faceRunner == null || reminderText == null)
            return;

        AttentionReading reading = faceRunner.Reading;

        if (reading == null)
        {
            awayTimer = 0f;
            focusedTimer = 0f;
            return;
        }

        bool lookingAway =
            reading.LookingDown >= lookingDownThreshold ||
            reading.HeadTurn >= headTurnThreshold;

        if (!reading.FacePresent)
            lookingAway = true;

        if (lookingAway)
        {
            awayTimer += Time.deltaTime;
            focusedTimer = 0f;
        }
        else
        {
            awayTimer = 0f;
            focusedTimer += Time.deltaTime;
        }

        // Show the reminder after looking away long enough.
        if (!reminderShown &&
            awayTimer >= secondsBeforeReminder)
        {
            ShowReminder();
        }

        // Hide the reminder when its timer expires
        // or the user has regained focus.
        if (reminderShown)
        {
            reminderTimer += Time.deltaTime;

            if (reminderTimer >= reminderDuration ||
                focusedTimer >= secondsToRegainFocus)
            {
                HideReminder();
            }
        }
    }

    public void ShowReminder()
    {
        // Prevent duplicate sounds while the reminder is visible.
        if (reminderShown)
            return;

        reminderShown = true;
        reminderTimer = 0f;

        if (reminderText != null)
        {
            reminderText.gameObject.SetActive(true);
        }

        // Play the quack using your existing AudioManager.
        if (quackSound != null && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySfxClip(quackSound);
        }
        else if (quackSound == null)
        {
            Debug.LogWarning(
                "AttentionReminder: No quack sound assigned!"
            );
        }
    }

    public void HideReminder()
    {
        reminderShown = false;
        reminderTimer = 0f;

        if (reminderText != null)
        {
            reminderText.gameObject.SetActive(false);
        }
    }

    public void ChangeSensitivity(float newSensitivity)
    {
        secondsBeforeReminder = newSensitivity switch
        {
            < 1f => 0f,
            < 2f => 1f,
            < 3f => 2f,
            < 4f => 5f,
            < 5f => 10f,
            < 6f => 30f,
            _ => float.PositiveInfinity // "Never"
        };

        UpdateLabel();
    }

    public void UpdateLabel()
    {
        string unit = Mathf.Approximately(secondsBeforeReminder, 1f) ? "second" : "seconds";
        sensitivityText.text = $"Reminder after {secondsBeforeReminder} {unit}.";

        if (secondsBeforeReminder == 0f)
            sensitivityText.text = "Sends reminder immediately.";

        if (secondsBeforeReminder == float.PositiveInfinity)
            sensitivityText.text = "Never sends a reminder.";
    }
}
