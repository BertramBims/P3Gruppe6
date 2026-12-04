using TMPro;
using UnityEngine;

/// <summary>
/// Shows how the battle is going: which horde it is, how many crabs are left and when the boss comes.
/// While a boss is on the beach it also shows its health, and it announces when one arrives or is beaten.
/// Put it on a UI object with a CanvasGroup.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class HordeView : MonoBehaviour
{
    [SerializeField] private EnemyHorde horde;
    [SerializeField] private CombatManager combatManager;

    [Header("Progress")]
    [SerializeField] private TMP_Text hordeText;
    [SerializeField] private TMP_Text crabsText;
    [SerializeField] private TMP_Text nextBossText;

    [Header("Boss")]
    [SerializeField] private GameObject bossBar;
    [Tooltip("Its right anchor follows the boss's health, so it must be stretched inside the bar.")]
    [SerializeField] private RectTransform bossFill;
    [SerializeField] private TMP_Text bossHealthText;

    [Header("Announcement")]
    [SerializeField] private GameObject announcement;
    [SerializeField] private TMP_Text announcementText;
    [SerializeField, Min(0f)] private float announcementDuration = 3.5f;
    [SerializeField] private Color arrivalColor = new Color(1f, 0.75f, 0.25f);
    [SerializeField] private Color victoryColor = new Color(0.5f, 1f, 0.5f);

    [Header("Texts")]
    [SerializeField] private string hordeFormat = "Horde {0}";
    [SerializeField] private string crabsFormat = "Crabs left: {0}";
    [SerializeField] private string nextBossFormat = "Hordes until boss: {0}";
    [SerializeField] private string bossHereText = "Boss fight!";
    [SerializeField] private string bossHealthFormat = "BOSS  {0} / {1}";
    [SerializeField] private string arrivalText = "A BOSS IS COMING!";
    [Tooltip("{0} = the XP that every duck type in the army got.")]
    [SerializeField] private string victoryFormat = "BOSS BEATEN!  +{0} XP";

    [Tooltip("{0} = the name of the new level. Comes under the text above.")]
    [SerializeField] private string newLevelFormat = "NEW LEVEL: {0}";

    private CanvasGroup group;
    private float announcementTimer;
    private int shownCrabs = -1;
    private int shownBossHealth = -1;

    private void Awake()
    {
        group = GetComponent<CanvasGroup>();
    }

    private void OnEnable()
    {
        horde.Spawned += HandleSpawned;
        horde.BossDefeated += HandleBossDefeated;
    }

    private void OnDisable()
    {
        horde.Spawned -= HandleSpawned;
        horde.BossDefeated -= HandleBossDefeated;
    }

    // The first horde spawns in Awake, before anyone could listen.
    private void Start()
    {
        HandleSpawned();

        if (DuckArmyManager.Instance != null)
        {
            DuckArmyManager.Instance.Progress.LevelUnlocked += HandleLevelUnlocked;
        }
    }

    private void OnDestroy()
    {
        if (DuckArmyManager.Instance != null)
        {
            DuckArmyManager.Instance.Progress.LevelUnlocked -= HandleLevelUnlocked;
        }
    }

    private void Update()
    {
        group.alpha = combatManager.IsRunning ? 1f : 0f;

        ShowCrabs();
        ShowBoss();

        // The focus warning is more important and sits in the same place.
        bool canAnnounce = combatManager.IsRunning && BattleState.IsFighting;

        if (canAnnounce && announcementTimer > 0f)
        {
            announcementTimer -= Time.deltaTime;
        }

        announcement.SetActive(canAnnounce && announcementTimer > 0f);
    }

    private void HandleSpawned()
    {
        bool isBossHere = horde.HordesUntilBoss == 0;

        hordeText.text = string.Format(hordeFormat, horde.HordeNumber);
        nextBossText.text = isBossHere ? bossHereText : string.Format(nextBossFormat, horde.HordesUntilBoss);
        nextBossText.gameObject.SetActive(horde.HordesUntilBoss >= 0);

        if (isBossHere)
        {
            Announce(arrivalText, arrivalColor);
        }
    }

    private void HandleBossDefeated(int xp)
    {
        Announce(string.Format(victoryFormat, xp), victoryColor);
    }

    // Comes right after the boss is beaten, so it's added to that announcement.
    private void HandleLevelUnlocked(LevelType level)
    {
        Announce(announcementText.text + "\n" + string.Format(newLevelFormat, level.DisplayName), victoryColor);
    }

    private void Announce(string message, Color color)
    {
        announcementText.text = message;
        announcementText.color = color;
        announcementTimer = announcementDuration;
    }

    // The texts are only built when a number changes, because a new text every frame makes garbage.
    private void ShowCrabs()
    {
        if (shownCrabs == horde.RemainingCrabs)
        {
            return;
        }

        shownCrabs = horde.RemainingCrabs;
        crabsText.text = string.Format(crabsFormat, shownCrabs);
    }

    private void ShowBoss()
    {
        UnitHealth boss = horde.Boss;
        bossBar.SetActive(boss != null);

        if (boss == null || shownBossHealth == boss.CurrentHealth)
        {
            return;
        }

        shownBossHealth = boss.CurrentHealth;
        bossFill.anchorMax = new Vector2(boss.CurrentHealth / (float)boss.MaxHealth, 1f);
        bossHealthText.text = string.Format(bossHealthFormat, boss.CurrentHealth, boss.MaxHealth);
    }
}
