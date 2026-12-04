using TMPro;
using UnityEngine;

/// <summary>
/// Shows clearly that the player has lost focus, and what it costs: a pulsing red frame
/// and how many ducks are still standing. When focus comes back it turns green until everyone is up.
/// Put it on a UI object with a CanvasGroup. The texts are optional, so the mini window can use fewer.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class FocusLostView : MonoBehaviour
{
    [SerializeField] private DuckPushback pushback;

    [Header("Parts")]
    [Tooltip("Only visible while the player is distracted. Optional: the mini window has its own.")]
    [SerializeField] private CanvasGroup redFrame;
    [SerializeField] private TMP_Text headingText;
    [SerializeField] private TMP_Text ducksText;

    [Header("Texts")]
    [SerializeField] private string lostHeading = "YOU LOST FOCUS!";
    [SerializeField] private string backHeading = "BACK IN FOCUS!";
    [Tooltip("{0} = ducks standing, {1} = ducks in the army.")]
    [SerializeField] private string ducksFormat = "Ducks standing: {0} of {1}";

    [Header("Look")]
    [SerializeField] private Color lostColor = new Color(1f, 0.35f, 0.3f);
    [SerializeField] private Color backColor = new Color(0.5f, 1f, 0.5f);
    [SerializeField, Min(0.1f)] private float fadeSpeed = 5f;
    [SerializeField, Min(0f)] private float pulseSpeed = 5f;

    [Tooltip("The green message stays at least this long, in seconds.")]
    [SerializeField, Min(0f)] private float backDuration = 2f;

    private CanvasGroup group;
    private float backTimer;
    private int shownStanding = -1;

    private void Awake()
    {
        group = GetComponent<CanvasGroup>();
        group.alpha = 0f;

        if (redFrame != null)
        {
            redFrame.alpha = 0f;
        }
    }

    private void Update()
    {
        bool isLost = BattleState.IsPushedBack;

        if (isLost)
        {
            backTimer = backDuration;
        }
        else if (pushback.StandingCount == pushback.TotalCount)
        {
            backTimer -= Time.deltaTime;
        }

        // Breaks and the end screen have their own messages.
        bool isVisible = isLost || (BattleState.IsFighting && backTimer > 0f);

        Fade(group, isVisible ? 1f : 0f);

        if (redFrame != null)
        {
            Fade(redFrame, isLost ? 0.75f + (0.25f * Mathf.Sin(Time.time * pulseSpeed)) : 0f);
        }

        if (isVisible)
        {
            ShowTexts(isLost);
        }
    }

    private void Fade(CanvasGroup target, float alpha)
    {
        target.alpha = Mathf.MoveTowards(target.alpha, alpha, fadeSpeed * Time.deltaTime);
    }

    private void ShowTexts(bool isLost)
    {
        Color color = isLost ? lostColor : backColor;

        if (headingText != null)
        {
            headingText.text = isLost ? lostHeading : backHeading;
            headingText.color = color;
        }

        if (ducksText == null)
        {
            return;
        }

        ducksText.color = color;

        // Only when it changes, because building a new text every frame makes garbage.
        if (shownStanding != pushback.StandingCount)
        {
            shownStanding = pushback.StandingCount;
            ducksText.text = string.Format(ducksFormat, shownStanding, pushback.TotalCount);
        }
    }
}
