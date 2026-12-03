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

        int minutes = Mathf.FloorToInt(progress.GetSeconds(goal) / 60f);
        int needed = Mathf.CeilToInt(goal.SecondsToUnlock / 60f);

        titleText.text = "Next unlock: " + goal.DisplayName;
        progressText.text = $"{minutes} / {needed} focused minutes";
        progressFill.fillAmount = progress.GetFraction(goal);
    }
}
