using System;
using UnityEngine;

/// <summary>
/// Health for a single unit. Put it on the crab prefab root.
/// It doesn't disable or destroy itself; it raises Died, and the horde decides what happens.
/// </summary>
public class UnitHealth : MonoBehaviour, IDamageable
{
    [Tooltip("Overwritten by EnemyHorde from the EnemyType. Only used if nothing sets it.")]
    [SerializeField, Min(1)] private int maxHealth = 10;

    private int currentHealth;

    public event Action<UnitHealth> Died;
    public event Action<int, int> HealthChanged; // (current, max), for health bars
    public event Action<int> DamageTaken;        // damage actually dealt, for hit effects

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public bool IsAlive => currentHealth > 0;

    private void Awake()
    {
        currentHealth = maxHealth;
    }

    public void SetMaxHealth(int value)
    {
        maxHealth = Mathf.Max(1, value);
        ResetHealth();
    }

    public void ResetHealth()
    {
        currentHealth = maxHealth;
        OnHealthChanged();
    }

    public void TakeDamage(int amount)
    {
        // The IsAlive check stops two ducks that hit on the same frame from "killing" the crab twice.
        if (amount <= 0 || !IsAlive)
        {
            return;
        }

        int dealt = Mathf.Min(amount, currentHealth);
        currentHealth -= dealt;
        OnHealthChanged();
        DamageTaken?.Invoke(dealt);

        if (currentHealth == 0)
        {
            OnDied();
        }
    }

    private void OnHealthChanged()
    {
        HealthChanged?.Invoke(currentHealth, maxHealth);
    }

    private void OnDied()
    {
        Died?.Invoke(this);
    }
}