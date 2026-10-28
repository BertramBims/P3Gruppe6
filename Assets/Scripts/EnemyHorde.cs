using System.Collections.Generic;
using UnityEngine;

public class EnemyHorde : MonoBehaviour
{
    private const int MaxPoolSize = 25;

    [SerializeField] private GameObject crabCapsulePrefab;
    [SerializeField] private int gridColumns = 5;
    [SerializeField] private float spacing = 1.5f;
    public int hordeSize = 100;

    private List<Enemy> enemies = new List<Enemy>(MaxPoolSize);

    private int currentHealth;
    private int maxHealth;
    private int individualHealth;
    private int damageTaken;
    private int deathCounter;

    void Awake()
    {
        BuildHorde();
        SetHealth();
        Respawn();
    }

    private void BuildHorde()
    {
        enemies.Clear();

        if (crabCapsulePrefab == null)
        {
            Debug.LogWarning("EnemyHorde: No CrabCapsule prefab assigned.");
            return;
        }

        int poolSize = Mathf.Min(MaxPoolSize, hordeSize);
        int rowCount = Mathf.CeilToInt(poolSize / (float)gridColumns);

        for (int i = 0; i < poolSize; i++)
        {
            GameObject enemyObject = Instantiate(crabCapsulePrefab, transform);
            Enemy enemy = enemyObject.GetComponent<Enemy>();

            if (enemy == null)
            {
                enemy = enemyObject.AddComponent<Enemy>();
            }

            int column = i % gridColumns;
            int row = i / gridColumns;
            float offsetX = (gridColumns - 1) * spacing * 0.5f;
            float offsetZ = (rowCount - 1) * spacing * 0.5f;

            enemyObject.transform.localPosition = new Vector3(
                (column * spacing) - offsetX,
                0f,
                (row * spacing) - offsetZ
            );
            enemyObject.transform.localRotation = Quaternion.identity;

            enemies.Add(enemy);
        }
    }

    private Enemy GetEnemyForIndex(int index)
    {
        if (enemies.Count == 0)
        {
            return null;
        }

        return enemies[index % enemies.Count];
    }

    private void SetHealth()
    {
        maxHealth = 0;
        int effectiveSize = Mathf.Max(hordeSize, enemies.Count);

        for (int i = 0; i < effectiveSize; i++)
        {
            Enemy enemy = GetEnemyForIndex(i);

            if (enemy != null && enemy.enemyType != null)
            {
                maxHealth += enemy.enemyType.health;
            }
        }

        individualHealth = effectiveSize > 0 ? maxHealth / effectiveSize : 0;
    }

    public void TakeDamage(int damage)
    {
        // Ensure that damage is not negative and that there are enemies in the horde
        if (damage <= 0 || enemies.Count == 0)
        {
            return;
        }

        currentHealth -= damage;
        damageTaken += damage;

        // Triggers a Crab Death every time the damage taken exceeds the average health of the horde
        while (damageTaken >= individualHealth && individualHealth > 0)
        {
            damageTaken -= individualHealth;
            Die();
        }
    }

    private void Die()
    {
        deathCounter++;

        if (enemies.Count == 0)
        {
            return;
        }

        Enemy defeatedEnemy = enemies[0];
        EnemyType enemyType = defeatedEnemy != null ? defeatedEnemy.enemyType : null;

        if (enemyType != null)
        {
            Debug.Log($"Awarded {enemyType.xp} XP");
            GameObject.Find("Canvas").GetComponent<SessionRewards>().AddXP(enemyType.xp);
            Debug.Log("0");

            if (Random.Range(0f, 100f) < enemyType.lootDropChance)
            {
                Debug.Log("Loot dropped!");
            }
        }

        if (deathCounter > hordeSize - MaxPoolSize)
        {
            enemies.RemoveAt(0);
            enemies.Add(defeatedEnemy);
            defeatedEnemy.gameObject.SetActive(false);
            return;
        }

        enemies.RemoveAt(0);
        enemies.Add(defeatedEnemy);
    }

    public bool IsDefeated()
    {
        return currentHealth <= 0;
    }

    public void Respawn()
    {
        currentHealth = maxHealth;
        damageTaken = 0;
        deathCounter = 0;

        foreach (Enemy enemy in enemies)
        {
            if (enemy.gameObject.activeInHierarchy == false)
            {
                enemy.gameObject.SetActive(true);
            }
        }

        Debug.Log("Enemy Horde respawned!");
    }
}