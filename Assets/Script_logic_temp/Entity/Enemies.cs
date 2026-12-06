using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[System.Serializable]
public class BossPhase
{
    public int TriggerHealthPercent { get; private set; }
    public int HealthPercentOnEnter { get; private set; }
    public string PhaseName { get; private set; }
    public string SpriteName { get; private set; }
    public int AiLevel { get; private set; }
    public List<Ability> Abilities { get; private set; }

    public BossPhase(int triggerHealthPercent, int healthPercentOnEnter,
                     string phaseName, string spriteName, int aiLevel,
                     List<Ability> abilities)
    {
        TriggerHealthPercent = triggerHealthPercent;
        HealthPercentOnEnter = healthPercentOnEnter;
        PhaseName = phaseName;
        SpriteName = spriteName;
        AiLevel = aiLevel;
        Abilities = abilities ?? new List<Ability>();
    }
}

[System.Serializable]
public class Enemies : Entity
{
    private const int HealthPerLevel = 10;
    private const int SpeedPerLevel = 1;
    private const int PowerPerLevel = 2;
    private const int DefensePerLevel = 1;

    [Header("AI by level")]
    [Tooltip("From this AI level, the enemy picks its strongest damage ability.")]
    [SerializeField] private int tacticianLevel = 2;

    [Tooltip("From this AI level, the enemy heals allies, applies DoTs and targets the weakest hero.")]
    [SerializeField] private int strategistLevel = 3;

    [Tooltip("Below this share of max health, smart enemies try to heal.")]
    [SerializeField, Range(0f, 1f)] private float healThreshold = 0.4f;
    [SerializeField, Min(1)] private int aiLevel = 1;

    private bool isBoss;
    private int levelOffset;
    private int baseLevel = 1;
    private int baseHealth;
    private int baseSpeed;
    private int basePhysicalPower;
    private int baseMagicalPower;
    private int basePhysicalDefense;
    private int baseMagicalDefense;
    private readonly List<BossPhase> bossPhases = new List<BossPhase>();
    private int currentBossPhaseIndex;

    [Header("Loot")]
    [SerializeField, Min(0)] private int goldMin;
    [SerializeField, Min(0)] private int goldMax;
    [SerializeField, Min(0)] private int dropRolls = 1;
    [SerializeField, Range(0f, 1f)] private float nothingChance;
    [SerializeField] private List<DropEntry> drops = new List<DropEntry>();

    // Grows with the level instead of being stored twice.
    
    public int ExperienceReward => level * 10;
    public int AiLevel => aiLevel;
    public bool IsBoss => isBoss;
    public int LevelOffset => levelOffset;
    public int BossPhaseNumber => isBoss ? currentBossPhaseIndex + 1 : 0;
    public event System.Action<Enemies, BossPhase, int> OnBossPhaseChanged;
    public int GoldMin => goldMin;
    public int GoldMax => goldMax;
    public int DropRolls => dropRolls;
    public float NothingChance => nothingChance;
    public IReadOnlyList<DropEntry> Drops => drops;

    protected override void Awake()
    {
        base.Awake();
        CaptureBaseStats();
        OnDamaged += HandleBossDamage;
    }

    // Set by the EnemyGenerator from the enemy's template.
    //sett drop when loot is created

    // Called by the FightManager after a victory.
    //giveLoot

    public void Initialize(string entityName, int level, int maxHealth, int speed,
                           int physicalPower, int magicalPower,
                           int physicalDefense, int magicalDefense,
                           List<Ability> startingAbilities = null,
                           int goldMin = 0, int goldMax = 0,
                           int dropRolls = 1, float nothingChance = 0f,
                           List<DropEntry> drops = null, int aiLevel = 1,
                           bool isBoss = false, List<BossPhase> bossPhases = null,
                           int levelOffset = 0)
    {
        this.entityName = entityName;
        this.level = Mathf.Max(1, level);
        this.maxHealth = maxHealth;
        this.health = maxHealth;
        this.speed = speed;
        this.physicalPower = physicalPower;
        this.magicalPower = magicalPower;
        this.physicalDefense = physicalDefense;
        this.magicalDefense = magicalDefense;
        CaptureBaseStats();
        this.levelOffset = levelOffset;
        this.goldMin = Mathf.Max(0, goldMin);
        this.goldMax = Mathf.Max(this.goldMin, goldMax);
        this.dropRolls = Mathf.Max(0, dropRolls);
        this.nothingChance = Mathf.Clamp01(nothingChance);
        this.drops = drops != null ? new List<DropEntry>(drops) : new List<DropEntry>();
        this.aiLevel = Mathf.Max(1, aiLevel);
        this.isBoss = isBoss;
        this.bossPhases.Clear();
        currentBossPhaseIndex = 0;
        if (isBoss && bossPhases != null)
        {
            int previousThreshold = 100;
            foreach (BossPhase phase in bossPhases)
            {
                if (phase == null ||
                    phase.TriggerHealthPercent <= 0 ||
                    phase.TriggerHealthPercent >= previousThreshold ||
                    phase.HealthPercentOnEnter <= 0 ||
                    phase.HealthPercentOnEnter > 100)
                {
                    Debug.LogWarning($"Enemies: invalid boss phase configuration for '{entityName}'.");
                    continue;
                }

                this.bossPhases.Add(phase);
                previousThreshold = phase.TriggerHealthPercent;
            }
        }

        abilities = startingAbilities != null
            ? new List<Ability>(startingAbilities)
            : new List<Ability>();
    }

    public void SetEncounterLevel(int encounterLevel)
    {
        level = Mathf.Max(1, encounterLevel);
        int levelDifference = level - baseLevel;

        maxHealth = Mathf.Max(1, baseHealth + levelDifference * HealthPerLevel);
        health = maxHealth;
        speed = baseSpeed + levelDifference * SpeedPerLevel;
        physicalPower = basePhysicalPower + levelDifference * PowerPerLevel;
        magicalPower = baseMagicalPower + levelDifference * PowerPerLevel;
        physicalDefense = basePhysicalDefense + levelDifference * DefensePerLevel;
        magicalDefense = baseMagicalDefense + levelDifference * DefensePerLevel;
    }

    private void CaptureBaseStats()
    {
        baseLevel = Mathf.Max(1, level);
        baseHealth = maxHealth;
        baseSpeed = speed;
        basePhysicalPower = physicalPower;
        baseMagicalPower = magicalPower;
        basePhysicalDefense = physicalDefense;
        baseMagicalDefense = magicalDefense;
    }

    private void HandleBossDamage(Entity damagedEntity, int damage)
    {
        if (!isBoss || currentBossPhaseIndex >= bossPhases.Count || maxHealth <= 0)
            return;

        BossPhase nextPhase = bossPhases[currentBossPhaseIndex];
        if (health * 100f / maxHealth > nextPhase.TriggerHealthPercent)
            return;

        currentBossPhaseIndex++;
        if (!string.IsNullOrWhiteSpace(nextPhase.PhaseName))
            entityName = nextPhase.PhaseName;

        aiLevel = Mathf.Max(1, nextPhase.AiLevel);
        abilities = new List<Ability>(nextPhase.Abilities);
        health = Mathf.Clamp(
            Mathf.RoundToInt(maxHealth * nextPhase.HealthPercentOnEnter / 100f),
            1,
            maxHealth);

        OnBossPhaseChanged?.Invoke(this, nextPhase, currentBossPhaseIndex + 1);
    }


    // AI entry point (called by the BattleManager on the enemy's turn)

    // opponents = the heroes, team = the enemy's own team 
    public BattleAction ChooseAction(IReadOnlyList<Entity> opponents, IReadOnlyList<Entity> team)
    {
        List<Entity> targets = opponents.Where(e => !e.IsDefeated()).ToList();
        List<Entity> friends = team.Where(e => !e.IsDefeated()).ToList();
        if (!friends.Contains(this)) friends.Add(this);

        if (targets.Count == 0)
            return new BattleAction(null, null);

        List<Ability> usable = abilities
            .Where(a => a.LevelRequired <= level && !IsOnCooldown(a))
            .ToList();

        if (aiLevel >= strategistLevel) return ChooseAsStrategist(usable, targets, friends);
        if (aiLevel >= tacticianLevel) return ChooseAsTactician(usable, targets);
        return ChooseAtRandom(usable, targets, friends);
    }

    // AI levels

    // Beast: random ability (or a basic attack), random target.
    private BattleAction ChooseAtRandom(List<Ability> usable, List<Entity> targets, List<Entity> friends)
    {
        int roll = Random.Range(0, usable.Count + 1);

        // Last roll = basic attack
        if (roll == usable.Count)
            return new BattleAction(null, PickRandom(targets));

        Ability ability = usable[roll];
        return new BattleAction(ability, TargetFor(ability, targets, friends, false));
    }

    // Tactician: heals itself when hurt, otherwise hits hard on a random hero.
    private BattleAction ChooseAsTactician(List<Ability> usable, List<Entity> targets)
    {
        Ability heal = usable.FirstOrDefault(a => a.EffectType == AbilityType.HEAL);
        if (heal != null && IsLowHealth(this))
            return new BattleAction(heal, this);

        return new BattleAction(StrongestDamage(usable), PickRandom(targets));
    }

    // Strategist: heals the weakest ally, spreads DoTs, finishes the weakest hero.
    private BattleAction ChooseAsStrategist(List<Ability> usable, List<Entity> targets, List<Entity> friends)
    {
        // 1. Heal the weakest ally if it is in danger.
        Ability heal = usable.FirstOrDefault(a => a.EffectType == AbilityType.HEAL);
        Entity weakestFriend = LowestHealthRatio(friends);
        if (heal != null && IsLowHealth(weakestFriend))
        {
            Entity healTarget = heal.TargetType == TargetType.Self ? this : weakestFriend;
            return new BattleAction(heal, healTarget);
        }

        // 2. Put a DoT on a hero that doesn't have this one yet.
        foreach (Ability dotAbility in usable.Where(a => a.DotEffect != null))
        {
            DotType type = dotAbility.DotEffect.DotType;
            Entity victim = targets.FirstOrDefault(t => !t.ActiveDotEffects.Any(d => d.DotType == type));
            if (victim != null)
                return new BattleAction(dotAbility, victim);
        }

        // 3. Strongest damage ability on the weakest hero.
        return new BattleAction(StrongestDamage(usable), LowestHealth(targets));
    }

    // Helpers

    private Entity TargetFor(Ability ability, List<Entity> enemies, List<Entity> friends, bool weakestEnemy)
    {
        switch (ability.TargetType)
        {
            case TargetType.Self:        return this;
            case TargetType.SingleAlly:  return LowestHealthRatio(friends);
            case TargetType.SingleEnemy: return weakestEnemy ? LowestHealth(enemies) : PickRandom(enemies);
            default:                     return null; // AllEnemies / AllAllies: BattleManager picks
        }
    }

    // Returns null if there is no damage ability: the caller then does a basic attack.
    private static Ability StrongestDamage(List<Ability> usable)
    {
        return usable
            .Where(a => a.EffectType == AbilityType.DAMAGE)
            .OrderByDescending(a => a.Damage)
            .FirstOrDefault();
    }

    private bool IsLowHealth(Entity entity)
    {
        return entity.Health < entity.MaxHealth * healThreshold;
    }

    private static Entity PickRandom(List<Entity> list)
    {
        return list[Random.Range(0, list.Count)];
    }

    private static Entity LowestHealth(List<Entity> list)
    {
        return list.OrderBy(e => e.Health).First();
    }

    private static Entity LowestHealthRatio(List<Entity> list)
    {
        return list.OrderBy(e => (float)e.Health / e.MaxHealth).First();
    }
}