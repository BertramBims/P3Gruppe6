using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Shows what the player is working towards and how far they are.</summary>
public class UnlockGoalView : MonoBehaviour
{
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private Image progressFill;

    [Tooltip("Optional. Names what was unlocked this session.")]
    [SerializeField] private TMP_Text unlockedText;

    [Tooltip("On: always shows the current goal, e.g. in the main menu. Off: another script calls Show.")]
    [SerializeField] private bool updatesItself;

    private void Start()
    {
        if (!updatesItself) return;

        DuckArmyManager.Instance.Progress.Changed += ShowCurrent;
        ShowCurrent();
    }

    private void OnDestroy()
    {
        if (updatesItself && DuckArmyManager.Instance != null)
        {
            DuckArmyManager.Instance.Progress.Changed -= ShowCurrent;
        }
    }

    private void ShowCurrent()
    {
        Show(DuckArmyManager.Instance.Progress, Array.Empty<string>());
    }

    public void Show(PlayerProgress progress, IReadOnlyList<string> newlyUnlocked)
    {
        if (unlockedText != null)
        {
            unlockedText.text = newlyUnlocked.Count > 0
                ? "Unlocked: " + string.Join(", ", newlyUnlocked) + "!"
                : "";
        }

        UnlockableItem goal = progress.Goal;

        if (goal == null)
        {
            titleText.text = "Everything is unlocked!";
            progressText.text = "";
            progressFill.fillAmount = 1f;
            return;
        }

        titleText.text = "Next unlock: " + goal.DisplayName;
        progressText.text = progress.GetMinutesText(goal);
        progressFill.fillAmount = progress.GetFraction(goal);
    }
}
