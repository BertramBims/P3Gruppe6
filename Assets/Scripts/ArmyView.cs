using System.Text;
using TMPro;
using UnityEngine;

/// <summary>
/// Shows the chosen army in the menu: a text with every slot, and the ducks standing in the room.
/// </summary>
public class ArmyView : MonoBehaviour
{
    [SerializeField] private TMP_Text armyText;

    [Tooltip("Where the ducks stand, one for each army slot.")]
    [SerializeField] private Transform[] stands;

    private DuckSoldierType[] shownDucks;
    private GameObject[] models;

    private PlayerProgress Progress => DuckArmyManager.Instance.Progress;

    private void Awake()
    {
        shownDucks = new DuckSoldierType[stands.Length];
        models = new GameObject[stands.Length];
    }

    private void OnEnable()
    {
        Progress.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (DuckArmyManager.Instance != null) Progress.Changed -= Refresh;

        for (int i = 0; i < stands.Length; i++)
        {
            ShowDuck(i, null);
        }
    }

    /// <summary>Shows a duck that isn't in the army on the first empty stand. Null shows only the army again.</summary>
    public void Preview(DuckSoldierType duck)
    {
        for (int i = 0; i < stands.Length; i++)
        {
            if (i < Progress.Army.Count) ShowDuck(i, Progress.Army[i]);
            else ShowDuck(i, i == Progress.Army.Count ? duck : null);
        }
    }

    private void Refresh()
    {
        Preview(null);
        armyText.text = GetArmyText();
    }

    private string GetArmyText()
    {
        StringBuilder text = new StringBuilder();
        text.AppendLine($"<b>YOUR ARMY: {Progress.ArmySize} DUCKS</b>");

        for (int i = 0; i < Progress.MaxArmyTypes; i++)
        {
            text.AppendLine(i < Progress.Army.Count
                ? $"{i + 1}. {Progress.Army[i].DisplayName} x {Progress.GetArmyCount(i)}"
                : $"{i + 1}. Empty");
        }

        if (!Progress.IsArmyFull)
        {
            text.Append($"<size=75%>+{DuckArmyManager.Instance.Catalog.DucksPerExtraType} ducks for every extra type</size>");
        }

        return text.ToString();
    }

    private void ShowDuck(int index, DuckSoldierType duck)
    {
        if (shownDucks[index] == duck) return;

        if (models[index] != null) Destroy(models[index]);

        shownDucks[index] = duck;
        if (duck == null || duck.battlePrefab == null) return;

        // Only the model child (the one with the TerrainAligner), not the parts that walk and fight.
        TerrainAligner model = duck.battlePrefab.GetComponentInChildren<TerrainAligner>();
        if (model == null) return;

        TerrainAligner copy = Instantiate(model, stands[index]);
        copy.enabled = false;
        copy.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        models[index] = copy.gameObject;
    }
}
