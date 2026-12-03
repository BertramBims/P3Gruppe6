using UnityEngine;

/// <summary>
/// Puts the equipped hat on a hero's head. Used by the hero in battle and the one in the menu.
/// </summary>
public class HeroHat : MonoBehaviour
{
    [Tooltip("Empty object on the head bone, so the hat follows the animation. Its up is the top of the head, its forward is the face.")]
    [SerializeField] private Transform hatSocket;

    private HatType shownHat;
    private GameObject hatObject;

    // In Start, because the army manager loads the save in its Awake.
    private void Start()
    {
        if (DuckArmyManager.Instance == null) return;

        DuckArmyManager.Instance.Progress.Changed += ShowEquipped;
        ShowEquipped();
    }

    private void OnDestroy()
    {
        if (DuckArmyManager.Instance != null)
        {
            DuckArmyManager.Instance.Progress.Changed -= ShowEquipped;
        }
    }

    public void ShowEquipped()
    {
        Show(DuckArmyManager.Instance.Progress.EquippedHat);
    }

    /// <summary>Shows any hat, even a locked one, without equipping it. Null shows a bare head.</summary>
    public void Show(HatType hat)
    {
        if (hat == shownHat) return;

        if (hatObject != null) Destroy(hatObject);

        shownHat = hat;
        if (hat == null || hat.Prefab == null) return;

        hatObject = Instantiate(hat.Prefab, hatSocket);
        hatObject.transform.SetLocalPositionAndRotation(hat.FitPosition, Quaternion.Euler(hat.FitRotation));
        hatObject.transform.localScale = Vector3.one * hat.FitScale;
    }
}
