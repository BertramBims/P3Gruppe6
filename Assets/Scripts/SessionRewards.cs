using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SessionRewards : MonoBehaviour
{
    // However much XP was earned, the bar fills in about this many steps.
    private const int GrantSteps = 30;

    // All XP one soldier has earned but not received yet.
    [Serializable]
    public struct XPGrant
    {
        public DuckSoldierInstance soldier;
        public int amount;
    }

    private readonly List<XPGrant> pendingGrants = new List<XPGrant>();
    private readonly List<string> unlockedThisSession = new List<string>();

    [SerializeField] private AudioClip _sessionEndSFX;

    public GameObject _sessionFinishedMenu;

    [Header("Another cycle button")]
    [SerializeField] private TMP_Text anotherCycleText;
    [Tooltip("{0} = break minutes, {1} = focus minutes.")]
    [SerializeField, TextArea] private string anotherCycleFormat = "ONE MORE CYCLE\n<size=60%>{0} min break, then {1} min focus</size>";

    private SetupMenu _setupMenu;
    private float xpCarry;

    // The ducks that are in this battle. A duck unlocked halfway didn't fight, so it gets no XP yet.
    private List<DuckSoldierInstance> fighters;

    [Header("Timeline overview")]
    [SerializeField] private SessionTimeline _timeline;
    [SerializeField] private TimelineView _timelineView;

    [Header("Unlock progress")]
    [SerializeField] private CombatManager combatManager;
    [SerializeField] private FocusProgressTracker focusTracker;
    [SerializeField] private UnlockGoalView goalView;

    [Header("Reward pacing")]
    public float delayBetweenGrants = 0.1f;

    private void Start()
    {
        // Only the end of the LAST cycle counts as "session finished".
        _setupMenu = GetComponent<SetupMenu>();
        _setupMenu.OnSessionComplete += OnSessionFinished;

        fighters = DuckArmyManager.Instance.GetArmySoldiers();
        DuckArmyManager.Instance.Progress.Unlocked += HandleUnlocked;
        DuckArmyManager.Instance.Progress.LevelUnlocked += HandleLevelUnlocked;
    }

    private void OnDestroy()
    {
        // Leaving in the middle of a session, or while the XP bar is still filling, keeps everything earned.
        GrantRemainingRewards();

        if (DuckArmyManager.Instance == null) return;

        DuckArmyManager.Instance.Progress.Unlocked -= HandleUnlocked;
        DuckArmyManager.Instance.Progress.LevelUnlocked -= HandleLevelUnlocked;
    }

    // Runs before objects are destroyed, so the army manager still exists.
    private void OnApplicationQuit()
    {
        GrantRemainingRewards();
    }

    // Every duck type in the army gets all of the XP, so bringing more types never costs levels.
    // Returns the XP each type got, with the hat bonus.
    public int AddXP(int baseAmount)
    {
        // XP is in whole numbers, so the fraction from the hat bonus is saved up for the next crabs.
        xpCarry += baseAmount * DuckArmyManager.Instance.Progress.GetHatMultiplier(HatBonus.XP);
        int amount = Mathf.FloorToInt(xpCarry + 0.001f);
        xpCarry -= amount;

        foreach (DuckSoldierInstance soldier in fighters)
        {
            AddPendingXP(soldier, amount);
        }

        return amount;
    }

    private void AddPendingXP(DuckSoldierInstance soldier, int amount)
    {
        int index = pendingGrants.FindIndex(grant => grant.soldier == soldier);

        if (index < 0)
        {
            pendingGrants.Add(new XPGrant { soldier = soldier, amount = amount });
            return;
        }

        XPGrant existing = pendingGrants[index];
        existing.amount += amount;
        pendingGrants[index] = existing;
    }

    public void OnSessionFinished()
    {
        // Freeze the battle, so nothing more is earned behind the menu.
        if (combatManager != null) combatManager.PauseForBreak();

        AudioManager.Instance.PlaySfxClip(_sessionEndSFX);
        _sessionFinishedMenu.SetActive(true);
        SetTimerVisible(false);

        if (anotherCycleText != null)
        {
            anotherCycleText.text = string.Format(anotherCycleFormat, SetupMenu.BreakMinutes, SetupMenu.SelectedMinutes);
        }

        if (_timeline != null)
        {
            _timeline.Stop();
            if (_timelineView != null) _timelineView.Show(_timeline);
        }

        if (focusTracker != null) focusTracker.Flush();
        if (goalView != null) goalView.Show(DuckArmyManager.Instance.Progress, unlockedThisSession);

        StartCoroutine(GrantAllRewards());
        Debug.Log("Session finished!");
    }

    public IEnumerator GrantAllRewards()
    {
        int mostXP = 0;

        foreach (XPGrant grant in pendingGrants)
        {
            mostXP = Mathf.Max(mostXP, grant.amount);
        }

        int step = Mathf.Max(1, Mathf.CeilToInt(mostXP / (float)GrantSteps));

        // All the bars fill at the same time.
        while (pendingGrants.Count > 0)
        {
            // Backwards, because a soldier that is done is removed from the list.
            for (int i = pendingGrants.Count - 1; i >= 0; i--)
            {
                GrantXP(i, step);
            }

            yield return new WaitForSeconds(delayBetweenGrants);
        }
    }

    // Gives one soldier in the list up to this much XP, and removes it from the list when it has everything.
    private void GrantXP(int index, int amount)
    {
        XPGrant grant = pendingGrants[index];
        int given = Mathf.Min(amount, grant.amount);
        grant.amount -= given;

        // Updated before granting, so the same XP can never be given twice.
        if (grant.amount <= 0) pendingGrants.RemoveAt(index);
        else pendingGrants[index] = grant;

        DuckArmyManager.Instance.GrantXP(grant.soldier, given);
    }

    private void GrantRemainingRewards()
    {
        if (DuckArmyManager.Instance == null) return;

        while (pendingGrants.Count > 0)
            GrantXP(0, pendingGrants[0].amount);
    }

    private void HandleUnlocked(UnlockableItem item)
    {
        unlockedThisSession.Add(item.DisplayName);
    }

    private void HandleLevelUnlocked(LevelType level)
    {
        unlockedThisSession.Add(level.DisplayName);
    }

    // Hooked to the "Another cycle" button in the done menu.
    public void StartAnotherCycle()
    {
        _sessionFinishedMenu.SetActive(false);
        SetTimerVisible(true);
        if (_timeline != null) _timeline.Resume();
        _setupMenu.ExtendSession();
    }

    // The clock only says 00:00 when the session is done, and it's in the same place as the buttons.
    private void SetTimerVisible(bool isVisible)
    {
        TMP_Text timerText = GetComponent<SessionTimer>().timerText;
        if (timerText != null) timerText.gameObject.SetActive(isVisible);
    }

    public void BackToMainMenu()
    {
        SceneManager.LoadScene("MenuScene");
    }
}
