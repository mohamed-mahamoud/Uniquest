using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FightTestButtons : MonoBehaviour
{
    [Header("Game")]
    [SerializeField] private FightManager fightManager;
    [SerializeField] private CharacterManager characterManager;

    [Header("Start a test fight (button: StartTestFight)")]
    [Tooltip("An enemy already placed in the scene (it needs the Enemies script).")]
    [SerializeField] private Enemies testEnemy;


    [Header("Texts (optional)")]
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text logText;
    [SerializeField] private int logLines = 12;

    [Header("Health display (optional)")]
    [SerializeField] private HealthDisplay heroHealth;
    [SerializeField] private HealthDisplay enemyHealth;

    [Header("Buttons (all optional: used to enable/disable and label them)")]
    [Tooltip("Shown only during the player's turn.")]
    [SerializeField] private GameObject actionsPanel;
    [SerializeField] private Button basicAttackButton;
    [SerializeField] private Button defendButton;
    [SerializeField] private Button fleeButton;
    [Tooltip("Slot 0 = the hero's first ability, slot 1 = the second... Linked to UseAbility(slot).")]
    [SerializeField] private Button[] abilityButtons;
    [Tooltip("Slot 0 = the first usable item (potion...). Linked to UseItem(slot).")]
    [SerializeField] private Button[] itemButtons;

    private readonly List<string> log = new List<string>();

    private void Start()
    {
        if (fightManager != null && characterManager != null && testEnemy != null &&
            !fightManager.IsFighting)
        {
            StartTestFight();
        }
    }

    // Starts a fight: the selected hero against the test enemy.
    public void StartTestFight()
    {
        if (fightManager == null || characterManager == null || testEnemy == null)
        {
            Log("Assign the FightManager, the CharacterManager and the Test Enemy.");
            return;
        }

        testEnemy.RestoreFull();
        log.Clear();
        if (heroHealth != null) heroHealth.ShowExperienceGain(0);

        bool started = fightManager.StartFight(characterManager.GetSelectedCharacters(),
                                               new List<Enemies> { testEnemy });
        if (!started) Log("The fight could not start (see the Console).");
    }

    // Starts a random encounter right now, as if the step counter was full.

    public void RestHeroes()
    {
        if (characterManager == null) return;

        characterManager.RestAll();
        Log("The heroes are fully rested.");
    }

    // Basic attack on the enemy.
    public void BasicAttack()
    {
        Submit(null);
    }

    // Slot = position in the hero's list of usable abilities (0 = first). Set it in the OnClick entry.
    public void UseAbility(int slot)
    {
        List<Ability> abilities = UsableAbilities(CurrentHero());
        if (slot < 0 || slot >= abilities.Count) return;

        Submit(abilities[slot]);
    }

    // Slot = position in the list of items usable in a fight (0 = first).

    public void Defend()
    {
        if (!fightManager.SubmitDefend()) Log("It is not your turn.");
    }

    public void Flee()
    {
        if (!fightManager.SubmitFlee()) Log("You cannot flee now.");
    }



    private void Submit(Ability ability)
    {
        if (fightManager == null) return;

        if (!fightManager.SubmitPlayerAction(ability, TargetFor(ability)))
            Log(ability != null && CurrentHero() != null && CurrentHero().IsOnCooldown(ability)
                ? "That ability is on cooldown."
                : "That action is not possible now.");
    }

    // 1 vs 1: the only enemy, or the hero himself for heals and buffs.
    private Entity TargetFor(Ability ability)
    {
        TargetType type = ability != null ? ability.TargetType : TargetType.SingleEnemy;

        switch (type)
        {
            case TargetType.SingleEnemy: return Foe();
            case TargetType.SingleAlly:  return CurrentHero();
            default:                     return null;   // Self, area: no target to give
        }
    }

    private Entity Foe()
    {
        return fightManager.EnemyTeam.FirstOrDefault(e => !e.IsDefeated());
    }

    // The hero whose turn it is, or the selected hero between fights.
    private Allies CurrentHero()
    {
        if (fightManager != null && fightManager.IsFighting && fightManager.HeroTeam.Count > 0)
            return fightManager.HeroTeam[0];

        return characterManager != null ? characterManager.SelectedCharacters.FirstOrDefault() : null;
    }

    private List<Ability> UsableAbilities(Allies hero)
    {
        if (hero == null) return new List<Ability>();

        return hero.Abilities.Where(a => a != null && a.LevelRequired <= hero.Level).ToList();
    }


    private void Update()
    {
        if (fightManager == null) return;

        bool playerTurn = fightManager.IsFighting && fightManager.State == FightState.PlayerTurn;
        Allies hero = CurrentHero();

        if (actionsPanel != null) actionsPanel.SetActive(playerTurn);

        SetInteractable(basicAttackButton, playerTurn);
        SetInteractable(defendButton, playerTurn);
        SetInteractable(fleeButton, playerTurn && fightManager.CanFlee);

        RefreshAbilityButtons(hero, playerTurn);
        RefreshHealth(hero);
        RefreshTexts();
    }

    // Bars and numbers for the hero and the enemy. Between fights it shows the selected
    // hero and the test enemy, so you can see them before starting.
    private void RefreshHealth(Allies hero)
    {
        Entity foe = fightManager.IsFighting ? fightManager.EnemyTeam.FirstOrDefault() : testEnemy;

        if (heroHealth != null) heroHealth.Show(hero);
        if (enemyHealth != null) enemyHealth.Show(foe);
    }

    private void RefreshAbilityButtons(Allies hero, bool playerTurn)
    {
        if (abilityButtons == null) return;

        List<Ability> abilities = UsableAbilities(hero);

        for (int i = 0; i < abilityButtons.Length; i++)
        {
            Button button = abilityButtons[i];
            if (button == null) continue;

            bool exists = i < abilities.Count;
            button.gameObject.SetActive(exists);
            if (!exists) continue;

            Ability ability = abilities[i];
            bool onCooldown = hero.IsOnCooldown(ability);

            SetLabel(button, onCooldown
                ? $"{ability.AbilityName} (cd {hero.GetCooldown(ability)})"
                : ability.AbilityName);
            button.interactable = playerTurn && !onCooldown;
        }
    }

    private void RefreshTexts()
    {
        if (statusText != null)
            statusText.text = BuildStatus();

        if (logText != null)
            logText.text = string.Join("\n", log);
    }

    private string BuildStatus()
    {
        if (!fightManager.IsFighting)
            return $"No fight ({fightManager.State})";

        string text = $"{fightManager.State}";

        foreach (Allies hero in fightManager.HeroTeam)
            text += "\n" + Describe(hero) + $"  XP {hero.Experience}/{hero.ExperienceToNextLevel}";

        foreach (Enemies enemy in fightManager.EnemyTeam)
            text += "\n" + Describe(enemy);

        return text;
    }

    private static string Describe(Entity e)
    {
        string name = string.IsNullOrEmpty(e.Name) ? e.gameObject.name : e.Name;
        string text = $"{name} (Lv {e.Level})  HP {e.Health}/{e.MaxHealth}";

        if (e.ActiveDotEffects.Count > 0) text += $"  DoT x{e.ActiveDotEffects.Count}";
        if (e.ActiveModifiers.Count > 0) text += $"  Buffs x{e.ActiveModifiers.Count}";
        if (e.IsGuarding) text += "  [GUARDING]";
        if (e.HasWeakness && e.IsWeaknessRevealed) text += $"  [weak to {e.Weakness}]";
        if (e.IsDefeated()) text += "  [DEFEATED]";

        return text;
    }

    private static void SetInteractable(Button button, bool value)
    {
        if (button != null) button.interactable = value;
    }

    private static void SetLabel(Button button, string text)
    {
        TMP_Text label = button.GetComponentInChildren<TMP_Text>();
        if (label != null) label.text = text;
    }



    private void OnEnable()
    {
        if (fightManager == null) return;

        fightManager.OnTurnStarted += HandleTurnStarted;
        fightManager.OnTurnSkipped += HandleTurnSkipped;
        fightManager.OnActionPerformed += HandleActionPerformed;
        fightManager.OnItemUsed += HandleItemUsed;
        fightManager.OnDefended += HandleDefended;
        fightManager.OnFleeFailed += HandleFleeFailed;
        fightManager.OnFightEnded += HandleFightEnded;
    }

    private void OnDisable()
    {
        if (fightManager == null) return;

        fightManager.OnTurnStarted -= HandleTurnStarted;
        fightManager.OnTurnSkipped -= HandleTurnSkipped;
        fightManager.OnActionPerformed -= HandleActionPerformed;
        fightManager.OnItemUsed -= HandleItemUsed;
        fightManager.OnDefended -= HandleDefended;
        fightManager.OnFleeFailed -= HandleFleeFailed;
        fightManager.OnFightEnded -= HandleFightEnded;
    }

    private static string NameOf(Entity e)
    {
        return string.IsNullOrEmpty(e.Name) ? e.gameObject.name : e.Name;
    }

    private void Log(string line)
    {
        log.Add(line);
        while (log.Count > logLines) log.RemoveAt(0);

        Debug.Log(line);
    }

    private void HandleTurnStarted(Entity e) { Log($"-- {NameOf(e)}'s turn"); }
    private void HandleTurnSkipped(Entity e) { Log($"   {NameOf(e)} is stunned and loses its turn"); }
    private void HandleDefended(Entity e) { Log($"   {NameOf(e)} defends"); }
    private void HandleFleeFailed(Entity e) { Log($"   {NameOf(e)} fails to flee"); }
    private void HandleFightEnded(FightState result)
    {
        if (result == FightState.Won)
        {
            int xp = fightManager.EnemyTeam.Sum(e => e.ExperienceReward);
            if (heroHealth != null) heroHealth.ShowExperienceGain(xp);
            Log($"== Victoire : +{xp} XP");
        }
        else
        {
            Log($"== Fight ended: {result}");
        }
    }

    private void HandleActionPerformed(Entity user, Ability ability, IReadOnlyList<Entity> targets)
    {
        string what = ability != null ? ability.AbilityName : "basic attack";
        string who = string.Join(", ", targets.Select(t => $"{NameOf(t)} {t.Health}/{t.MaxHealth}"));
        Log($"   {NameOf(user)}: {what} -> {who}");
    }

    private void HandleItemUsed(Entity user, Item item, Entity target)
    {
        Log($"   {NameOf(user)} uses {item.ItemName} on {NameOf(target)} ({target.Health}/{target.MaxHealth})");
    }

    private void HandleLoot(IReadOnlyList<Item> loot)
    {
        Log(loot.Count == 0
            ? "   No loot"
            : "   Loot: " + string.Join(", ", loot.Select(i => i.ItemName)));
    }

    // One health display: a bar, a name, "85 / 100", and the last change (-12 / +30).
    // Every field is optional.
    [System.Serializable]
    public class HealthDisplay
    {
        [SerializeField] private Slider bar;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text valueText;
        [Tooltip("Shows the last change (-12, +30) for a moment, to see who just lost health.")]
        [SerializeField] private TMP_Text changeText;
        [SerializeField] private float changeDuration = 1.5f;

        private Entity tracked;
        private int lastHealth;
        private int lastChange;
        private float changeAt = -999f;
        private int experienceGain;

        public void ShowExperienceGain(int amount)
        {
            experienceGain = Mathf.Max(0, amount);
        }

        public void Show(Entity entity)
        {
            if (entity == null)
            {
                Clear();
                return;
            }

            // A different fighter: start from its current health, no fake "change".
            if (entity != tracked)
            {
                tracked = entity;
                lastHealth = entity.Health;
                lastChange = 0;
                changeAt = -999f;
            }

            if (entity.Health != lastHealth)
            {
                lastChange = entity.Health - lastHealth;
                lastHealth = entity.Health;
                changeAt = Time.time;
            }

            if (bar != null)
            {
                bar.maxValue = entity.MaxHealth;
                bar.value = entity.Health;
            }

            if (nameText != null)
            {
                string name = string.IsNullOrEmpty(entity.Name) ? entity.gameObject.name : entity.Name;
                Allies hero = entity as Allies;
                nameText.text = hero != null
                    ? $"{name} (Lv {hero.Level})  XP {hero.Experience}/{hero.ExperienceToNextLevel}" +
                      (experienceGain > 0 ? $"  (+{experienceGain} XP)" : "")
                    : $"{name} (Lv {entity.Level})";
            }

            if (valueText != null)
                valueText.text = $"{entity.Health} / {entity.MaxHealth}";

            if (changeText != null)
            {
                bool recent = Time.time - changeAt < changeDuration && lastChange != 0;
                changeText.text = recent ? (lastChange > 0 ? "+" : "") + lastChange : "";
            }
        }

        private void Clear()
        {
            tracked = null;

            if (bar != null) { bar.maxValue = 1; bar.value = 0; }
            if (nameText != null) nameText.text = "";
            if (valueText != null) valueText.text = "";
            if (changeText != null) changeText.text = "";
        }
    }
}