using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DuckSoldierCard : MonoBehaviour
{
    [Header("References")]
    public Image portraitImage;
    public TMP_Text nameText;
    public TMP_Text levelText;
    public Image xpFill;
    public TMP_Text xpText;

    public DuckSoldierInstance soldier;
    private DuckSoldierType type;

    public DuckSoldierType Type => type;

    public void Setup(DuckSoldierInstance soldier, DuckSoldierType type)
    {
        this.soldier = soldier;
        this.type = type;
        Refresh();
    }

    public void Refresh()
    {
        if (soldier == null || type == null) return;

        if (portraitImage != null)
        {
            portraitImage.sprite = type.portrait;
            portraitImage.enabled = type.portrait != null; // no white square while the art is missing
        }

        if (nameText != null) nameText.text = type.soldierName;
        if (levelText != null) levelText.text = $"Lv. {soldier.level}";

        // XP bar: fraction of the way from current level to next.
        int intoLevel = soldier.XPIntoCurrentLevel(type);
        int cap = soldier.XPCapForNextLevel(type);
        float fraction = cap > 0 ? (float)intoLevel / cap : 0f;

        if (xpFill != null) xpFill.fillAmount = Mathf.Clamp01(fraction);
        if (xpText != null) xpText.text = $"{intoLevel} / {cap}";
    }
}
