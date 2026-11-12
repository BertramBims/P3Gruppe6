/// <summary>
/// Anything that can take damage. Attackers talk to this interface,
/// so they don't need to know whether they're hitting a crab, a barrel or a boss.
/// </summary>
public interface IDamageable
{
    bool IsAlive { get; }

    void TakeDamage(int amount);
}