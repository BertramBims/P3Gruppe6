using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SessionRewards : MonoBehaviour
{
    // One unit of XP earned by one soldier during the session.
    [Serializable]
    public struct XPGrant
    {
        public DuckSoldierInstance soldier;
        public int amount;
    }

    private List<XPGrant> pendingGrants = new List<XPGrant>();

    [SerializeField] private AudioClip _sessionEndSFX;

    public GameObject _sessionFinishedMenu;

    private SetupMenu _setupMenu;

    [Header("Timeline overview")]
    [SerializeField] private SessionTimeline _timeline;
    [SerializeField] private TimelineView _timelineView;

    [Header("Reward pacing")]
    public float delayBetweenGrants = 0.1f;

    private void Start()
    {
        // Only the end of the LAST cycle counts as "session finished".
        _setupMenu = GetComponent<SetupMenu>();
        _setupMenu.OnSessionComplete += OnSessionFinished;
    }

    public void AddXP(int amount)
    {
        DuckSoldierInstance soldier = DuckArmyManager.Instance.ownedSoldiers[0];
        pendingGrants.Add(new XPGrant { soldier = soldier, amount = amount });
    }

    public void OnSessionFinished()
    {
        AudioManager.Instance.PlaySfxClip(_sessionEndSFX);
        _sessionFinishedMenu.SetActive(true);

        if (_timeline != null)
        {
            _timeline.Stop();
            if (_timelineView != null) _timelineView.Show(_timeline);
        }

        StartCoroutine(GrantAllRewards());
        Debug.Log("Session finished!");
    }

    public IEnumerator GrantAllRewards()
    {
        foreach (var grant in pendingGrants)
        {
            DuckArmyManager.Instance.GrantXP(grant.soldier, grant.amount);
            yield return new WaitForSeconds(delayBetweenGrants);
        }

        pendingGrants.Clear();
        SaveSystem.Save(DuckArmyManager.Instance);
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
