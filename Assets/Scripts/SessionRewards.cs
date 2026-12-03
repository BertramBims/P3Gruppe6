using System;
using System.Collections;
using System.Collections.Generic;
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

    private SetupMenu _setupMenu;
    private float xpCarry;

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

        DuckArmyManager.Instance.Progress.Unlocked += HandleUnlocked;
    }

    private void OnDestroy()
    {
        // Leaving in the middle of a session, or while the XP bar is still filling, keeps everything earned.
        GrantRemainingRewards();

        if (DuckArmyManager.Instance != null)
            DuckArmyManager.Instance.Progress.Unlocked -= HandleUnlocked;
    }

    // Runs before objects are destroyed, so the army manager still exists.
    private void OnApplicationQuit()
    {
        GrantRemainingRewards();
    }

    public void AddXP(int baseAmount)
    {
        // XP is in whole numbers, so the fraction from the hat bonus is saved up for the next crabs.
        xpCarry += baseAmount * DuckArmyManager.Instance.Progress.GetHatMultiplier(HatBonus.XP);
        int amount = Mathf.FloorToInt(xpCarry + 0.001f);
        xpCarry -= amount;

        DuckSoldierInstance soldier = DuckArmyManager.Instance.ownedSoldiers[0];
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
        while (pendingGrants.Count > 0)
        {
            int step = Mathf.CeilToInt(pendingGrants[0].amount / (float)GrantSteps);

            for (int i = 0; i < GrantSteps && pendingGrants.Count > 0; i++)
            {
                if (GrantFirst(step)) break;
                yield return new WaitForSeconds(delayBetweenGrants);
            }
        }
    }

    // Gives the first soldier in the list up to this much XP. Returns true when that soldier is done.
    private bool GrantFirst(int amount)
    {
        XPGrant grant = pendingGrants[0];
        int given = Mathf.Min(amount, grant.amount);
        grant.amount -= given;

        // Updated before granting, so the same XP can never be given twice.
        bool isDone = grant.amount <= 0;
        if (isDone) pendingGrants.RemoveAt(0);
        else pendingGrants[0] = grant;

        DuckArmyManager.Instance.GrantXP(grant.soldier, given);
        return isDone;
    }

    private void GrantRemainingRewards()
    {
        if (DuckArmyManager.Instance == null) return;

        while (pendingGrants.Count > 0)
            GrantFirst(pendingGrants[0].amount);
    }

    private void HandleUnlocked(UnlockableItem item)
    {
        unlockedThisSession.Add(item.DisplayName);
    }

    // Hooked to the "Another cycle" button in the done menu.
    public void StartAnotherCycle()
    {
        _sessionFinishedMenu.SetActive(false);
        if (_timeline != null) _timeline.Resume();
        _setupMenu.ExtendSession();
    }

    public void BackToMainMenu()
    {
        SceneManager.LoadScene("MenuScene");
    }
}
