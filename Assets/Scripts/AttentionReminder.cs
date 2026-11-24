
using TMPro;
using UnityEngine;

public class AttentionReminder : MonoBehaviour
{
    [Header("References")]
    public AttentionFaceLandmarkerRunner faceRunner;
    public TMP_Text reminderText;
    public AudioClip quackSound;

    [Header("Detection Settings")]
    [Tooltip("The reminder fires from the same decision that pauses the ducks (CombatManager), " +
             "so it follows the calibrated thresholds and also catches unapproved apps.")]
    public CombatManager combatManager;
    public ProcrastinationMonitor monitor;

    [Header("Messages")]
    [TextArea] public string lookingAwayMessage = "Quack! You are distracted. Time to refocus!";
    [Tooltip("{0} is replaced with the name of the app.")]
    [TextArea] public string wrongAppMessage = "Quack! {0} isn't on your approved list. Back to work!";
    [Tooltip("{0} is replaced with the site, e.g. YouTube.")]
    [TextArea] public string wrongSiteMessage = "Quack! {0} isn't on your approved websites. Back to work!";

    // How long an unapproved app must be in front before the notification fires.
    // Diagnostics already waits its own grace period, so this can be small.
    public float secondsBeforeAppReminder = 0f;

    public float secondsBeforeReminder = 8f;
    public float secondsToRegainFocus = 2f;
    public float reminderDuration = 5f;

    private float awayTimer;
    private float appTimer;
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
        if (combatManager == null || reminderText == null)
            return;

        // Nothing to remind about outside a running focus block (setup, calibration, breaks, done menu).
        if (!combatManager.IsRunning)
        {
            awayTimer = 0f;
            appTimer = 0f;
            focusedTimer = 0f;
            if (reminderShown) HideReminder();
            return;
        }

        // Same decision that makes the ducks stop fighting: it uses the calibrated face
        // reading plus the approved-apps check.
        bool distracted = combatManager.IsDistracted;
        bool wrongApp = monitor != null && monitor.AppScore > 0f;

        if (wrongApp)
        {
            appTimer += Time.deltaTime;
            awayTimer = 0f;
        }
        else
        {
            appTimer = 0f;
            awayTimer = distracted ? awayTimer + Time.deltaTime : 0f;
        }

        if (distracted || wrongApp)
            focusedTimer = 0f;
        else
            focusedTimer += Time.deltaTime;

        // Show the reminder once the (app or face) distraction has lasted long enough.
        bool due = (wrongApp && appTimer >= secondsBeforeAppReminder) ||
                   (!wrongApp && distracted && awayTimer >= secondsBeforeReminder);

        if (due)
        {
            if (!reminderShown)
                ShowReminder(wrongApp);
            else
                reminderText.text = BuildMessage(wrongApp); // reason changed while showing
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

    private string BuildMessage(bool wrongApp)
    {
        if (!wrongApp)
            return lookingAwayMessage;

        // A site name ("YouTube") when it's a browser tab, otherwise the app's process name.
        string app = monitor != null && monitor.SystemDiagnostics != null
            ? monitor.SystemDiagnostics.currentDistractionLabel
            : "";

        if (string.IsNullOrEmpty(app)) app = "This app";

        bool isSite = monitor != null && monitor.SystemDiagnostics != null &&
                      monitor.SystemDiagnostics.currentDistractionIsWebsite;

        return string.Format(isSite ? wrongSiteMessage : wrongAppMessage, app);
    }

    public void ShowReminder(bool wrongApp = false)
    {
        // Prevent duplicate sounds while the reminder is visible.
        if (reminderShown)
            return;

        reminderShown = true;
        reminderTimer = 0f;

        if (reminderText != null)
        {
            reminderText.text = BuildMessage(wrongApp);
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
