using UnityEngine;

/// <summary>
/// Anything the player can unlock by staying focused: a duck type, a hat, and so on.
/// </summary>
public abstract class UnlockableItem : ScriptableObject
{
    [Header("Unlocking")]
    [Tooltip("The player has this from the very beginning.")]
    [SerializeField] private bool ownedFromStart;

    [Tooltip("Focused minutes needed to unlock it.")]
    [SerializeField, Min(1f)] private float minutesToUnlock = 24f;

    public abstract string DisplayName { get; }

    /// <summary>The save file uses the ASSET NAME, so renaming the asset makes players lose it.</summary>
    public string Id => name;

    public bool OwnedFromStart => ownedFromStart;
    public float SecondsToUnlock => minutesToUnlock * 60f;
}
