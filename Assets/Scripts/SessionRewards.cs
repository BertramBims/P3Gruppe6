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

    [Header("Reward pacing")]
    public float delayBetweenGrants = 0.1f;

    private void Start()
    {
        GetComponent<SessionTimer>().OnTimerComplete += OnSessionFinished;
    }

    public void AddXP(int amount)
    {
        Debug.Log("-1");
        DuckSoldierInstance soldier = DuckArmyManager.Instance.ownedSoldiers[0];
        Debug.Log("1");
        pendingGrants.Add(new XPGrant { soldier = soldier, amount = amount });
        Debug.Log("2");
    }

    public void OnSessionFinished()
    {
        AudioManager.Instance.PlaySfxClip(_sessionEndSFX);
        _sessionFinishedMenu.SetActive(true);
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
    }

    public void BackToMainMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }
}
