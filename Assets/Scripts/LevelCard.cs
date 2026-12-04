using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>One level in the menu. The whole card is a button. LevelSelect decides what a click does.</summary>
public class LevelCard : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private Image background;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text statusText;

    [Header("Colours")]
    [SerializeField] private Color normalColor = new Color(0f, 0f, 0f, 0.6f);
    [SerializeField] private Color selectedColor = new Color(0.2f, 0.5f, 0.25f, 0.9f);

    [Tooltip("How visible the texts of a locked level are.")]
    [SerializeField, Range(0f, 1f)] private float lockedTextAlpha = 0.5f;

    [Header("Texts")]
    [SerializeField] private string beatenText = "Beaten";
    [SerializeField] private string notBeatenText = "Beat the boss";
    [Tooltip("{0} = the level that has to be beaten first.")]
    [SerializeField] private string lockedFormat = "Locked: beat {0} first";

    public event Action<LevelCard> Clicked;

    public LevelType Level { get; private set; }

    private void Awake()
    {
        button.onClick.AddListener(() => Clicked?.Invoke(this));
    }

    public void Setup(LevelType level)
    {
        Level = level;
        nameText.text = level.DisplayName;
    }

    public void Refresh(PlayerProgress progress)
    {
        bool isUnlocked = progress.IsLevelUnlocked(Level);

        button.interactable = isUnlocked;
        background.color = progress.SelectedLevel == Level ? selectedColor : normalColor;
        nameText.alpha = isUnlocked ? 1f : lockedTextAlpha;
        statusText.alpha = nameText.alpha;
        statusText.text = GetStatus(progress, isUnlocked);
    }

    private string GetStatus(PlayerProgress progress, bool isUnlocked)
    {
        if (!isUnlocked) return string.Format(lockedFormat, progress.GetPreviousLevel(Level).DisplayName);

        return progress.IsLevelBeaten(Level) ? beatenText : notBeatenText;
    }
}
