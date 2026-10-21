using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CombatManager : MonoBehaviour
{
    private PlayerHorde playerHorde;
    private EnemyHorde enemyHorde;
    [SerializeField] private ProcrastinationMonitor procrastinationMonitor;


    public float combatDuration = 60f;
    public float attackInterval = 1f;

    private float timer;

    void Start()
    {
        enemyHorde = FindFirstObjectByType<EnemyHorde>();
        playerHorde = FindFirstObjectByType<PlayerHorde>();
        StartCoroutine(CombatLoop());
    }

    IEnumerator CombatLoop()
    {
        timer = combatDuration;

        while (timer > 0)
        {
            // Player horde attacks
            while (procrastinationMonitor.DistractionScore > 0.35f)
            {
                yield return null; // Wait until the player stops procrastinating
            }
            enemyHorde.TakeDamage(playerHorde.TotalDamage());

            // Respawn enemy horde if defeated
            if (enemyHorde.IsDefeated())
            {
                enemyHorde.Respawn();
            }

            yield return new WaitForSeconds(attackInterval);

            timer -= attackInterval;
        }

        Debug.Log("Combat finished!");
    }
}