using System;
using System.Collections.Generic;
using UnityEngine;

// Base class for everything that fights (heroes and enemies).
public abstract class Entity : MonoBehaviour
{
    [Header("Identity")]
    [SerializeField] protected string entityName;
    [SerializeField] protected int level = 1;

    [Header("Combat Stats")]
    [SerializeField] protected int maxHealth = 100;
    [SerializeField] protected int speed = 10;
    [SerializeField] protected int physicalPower = 10;
    [SerializeField] protected int magicalPower = 10;
    [SerializeField] protected int physicalDefense = 0;
    [SerializeField] protected int magicalDefense = 0;

    [Header("Weakness (optional)")]
    [SerializeField] protected bool hasWeakness = false;
    [SerializeField] protected DamageType weakness = DamageType.MAGIC;
    [Tooltip("0.25 = +25% damage taken from the weakness type.")]
    [SerializeField, Range(0f, 1f)] protected float weaknessBonus = 0.25f;

    [Header("Abilities")]
    [SerializeField] protected List<Ability> abilities = new List<Ability>();

    protected int health;

    private readonly List<DotEffect> activeDots = new List<DotEffect>();
    private readonly List<StatModifier> activeModifiers = new List<StatModifier>();
    private readonly Dictionary<Ability, int> cooldowns = new Dictionary<Ability, int>();
    private int skipTurns;
    private int guardTurns;
    private bool weaknessRevealed;

    // Read-only access for other classes.
    // Stats include the temporary buffs and debuffs.

    public string Name => entityName;
    public int Level => level;
    public virtual int MaxHealth => maxHealth;
    public int Health => health;
    public virtual int Speed => Mathf.Max(0, speed + ModifierTotal(StatType.Speed));
    public virtual int PhysicalDefense => Mathf.Max(0, physicalDefense + ModifierTotal(StatType.PhysicalDefense));
    public virtual int MagicalDefense => Mathf.Max(0, magicalDefense + ModifierTotal(StatType.MagicalDefense));
    public IReadOnlyList<Ability> Abilities => abilities;
    public IReadOnlyList<DotEffect> ActiveDotEffects => activeDots;
    public IReadOnlyList<StatModifier> ActiveModifiers => activeModifiers;

    // Virtual: Allies overrides these to add its weapon's damage.
    public virtual int PhysicalPower => Mathf.Max(0, physicalPower + ModifierTotal(StatType.PhysicalPower));
    public virtual int MagicalPower => Mathf.Max(0, magicalPower + ModifierTotal(StatType.MagicalPower));

    public bool HasWeakness => hasWeakness;
    public DamageType Weakness => weakness;

    // The weakness always works, but the UI should only SHOW it once it is revealed.
    public bool IsWeaknessRevealed => weaknessRevealed;

    // True while this entity takes the hits aimed at its teammates.
    public bool IsGuarding => guardTurns > 0 && !IsDefeated();

    // Events for the UI

    public event Action<Entity, int> OnDamaged;   // entity, damage taken
    public event Action<Entity, Entity, int> OnCriticalHit; // attacker, target, damage before defense
    public event Action<Entity, DotType, int> OnDotDamage; // entity, effect type, damage taken
    public event Action<Entity, int> OnHealed;    // entity, amount healed
    public event Action<Entity> OnDefeated;
    public event Action<Entity> OnRevived;
    public event Action<Entity> OnWeaknessRevealed;

    // Unity

    protected virtual void Awake()
    {
        health = maxHealth;
    }


    // Combat

    // Basic attack (no ability): physical damage.
    public virtual void Attack(Entity target)
    {
        if (target == null || target.IsDefeated()) return;

        DealDamage(target, PhysicalPower, DamageType.PHYSICAL);
    }

    public virtual float CriticalChance => 0f;
    public virtual float CriticalMultiplier => 1.5f;

    public int DealDamage(Entity target, int amount, DamageType damageType)
    {
        if (target == null || target.IsDefeated() || amount <= 0)
            return 0;

        bool critical = damageType != DamageType.TRUE_DAMAGE &&
                        UnityEngine.Random.value < Mathf.Clamp01(CriticalChance);
        int finalAmount = critical
            ? Mathf.Max(1, Mathf.RoundToInt(amount * CriticalMultiplier))
            : amount;

        if (critical)
            OnCriticalHit?.Invoke(this, target, finalAmount);

        return target.TakeDamage(finalAmount, damageType);
    }

    // Defense reduces PHYSICAL and MAGIC damage. TRUE_DAMAGE ignores it.
    // A weakness adds extra damage. Returns the damage really taken (0 if none).
    public virtual int TakeDamage(int amount, DamageType damageType)
    {
        if (IsDefeated() || amount <= 0) return 0;

        int damageTaken = amount;

        if (damageType != DamageType.TRUE_DAMAGE)
        {
            float defense = damageType == DamageType.PHYSICAL ? PhysicalDefense : MagicalDefense;
            float damageReduction = defense / (defense + 100 + level);
            damageTaken = Mathf.RoundToInt(amount * (1f - damageReduction));
        }

        if (hasWeakness && damageType == weakness)
            damageTaken = Mathf.RoundToInt(damageTaken * (1f + weaknessBonus));

        damageTaken = Mathf.Max(1, damageTaken);
        health = Mathf.Max(0, health - damageTaken);

        OnDamaged?.Invoke(this, damageTaken);

        if (health == 0)
        {
            ClearEffects();
            OnDefeated?.Invoke(this);
        }

        return damageTaken;
    }

    public void Heal(int amount)
    {
        if (IsDefeated() || amount <= 0) return;

        int healed = Mathf.Min(amount, maxHealth - health);
        health += healed;

        OnHealed?.Invoke(this, healed);
    }

    public bool IsDefeated()
    {
        return health <= 0;
    }

    // Brings a defeated entity back with a share of its max health.
    public void Revive(int healthPercent)
    {
        if (!IsDefeated()) return;

        health = Mathf.Clamp(MaxHealth * healthPercent / 100, 1, MaxHealth);
        ClearEffects();

        OnRevived?.Invoke(this);
    }

    // Full health, no effect left. Used for resting and for resetting an enemy.
    public void RestoreFull()
    {
        health = MaxHealth;
        ClearEffects();
    }

    // Weakness

    // Set by the EnemyGenerator from the enemy's template.
    public void SetWeakness(bool has, DamageType type, float bonus)
    {
        hasWeakness = has;
        weakness = type;
        weaknessBonus = bonus;
    }

    public void RevealWeakness()
    {
        if (!hasWeakness || weaknessRevealed) return;

        weaknessRevealed = true;
        OnWeaknessRevealed?.Invoke(this);
    }

    // Damage over time

    public void ApplyDot(DotEffect effect)
    {
        if (effect == null || IsDefeated()) return;

        // Not stackable and same type already active: ignored.
        if (!effect.CanStack && activeDots.Exists(d => d.DotType == effect.DotType))
            return;

        // Store a copy: the original lives in an Ability asset and must never change.
        activeDots.Add(effect.Clone());
    }

    // Buffs and debuffs

    public void ApplyModifier(StatModifier modifier)
    {
        if (modifier == null || IsDefeated()) return;

        // Not stackable: replaces the same kind of modifier (same stat, same direction),
        // which refreshes its duration.
        if (!modifier.CanStack)
        {
            activeModifiers.RemoveAll(m =>
                m.Stat == modifier.Stat && Math.Sign(m.Amount) == Math.Sign(modifier.Amount));
        }

        activeModifiers.Add(modifier.Clone());
    }

    private int ModifierTotal(StatType stat)
    {
        int total = 0;
        foreach (StatModifier m in activeModifiers)
        {
            if (m.Stat == stat) total += m.Amount;
        }
        return total;
    }

    // Guarding (tank)

    // Lasts a number of this entity's own turns.
    public void StartGuarding(int turns)
    {
        guardTurns = Mathf.Max(guardTurns, turns);
    }


    // Cooldowns


    public bool IsOnCooldown(Ability ability)
    {
        return ability != null && cooldowns.ContainsKey(ability);
    }

    public int GetCooldown(Ability ability)
    {
        return ability != null && cooldowns.TryGetValue(ability, out int turns) ? turns : 0;
    }

    // Called by the FightManager after the ability was used.
    // Cooldown 3 = usable again on this entity's 3rd turn after.
    // Cooldowns are cleared at the end of a fight
    public void StartCooldown(Ability ability)
    {
        if (ability != null && ability.Cooldown > 0)
            cooldowns[ability] = ability.Cooldown;
    }

    // Start of turn


    // Called by the FightManager at the start of this entity's turn.
    public void ProcessTurnEffects()
    {
        // 1. Damage over time
        for (int i = activeDots.Count - 1; i >= 0; i--)
        {
            DotEffect dot = activeDots[i];
            int healthBefore = Health;
            dot.Tick(this);
            int damageTaken = Mathf.Max(0, healthBefore - Health);
            OnDotDamage?.Invoke(this, dot.DotType, damageTaken);

            if (dot.TurnsLeft <= 0)
                activeDots.RemoveAt(i);

            if (IsDefeated()) return;
        }

        // 2. Buffs and debuffs wear off
        for (int i = activeModifiers.Count - 1; i >= 0; i--)
        {
            activeModifiers[i].Tick();

            if (activeModifiers[i].IsExpired)
                activeModifiers.RemoveAt(i);
        }

        // 3. Guard wears off
        if (guardTurns > 0) guardTurns--;

        // 4. Cooldowns count down
        List<Ability> keys = new List<Ability>(cooldowns.Keys);
        foreach (Ability ability in keys)
        {
            cooldowns[ability]--;
            if (cooldowns[ability] <= 0)
                cooldowns.Remove(ability);
        }
    }

  
    // Removing effects

    public void ClearDots()
    {
        activeDots.Clear();
    }

    // Removes damage over time and all debuffs (SUPPORT abilities).
    public void Cleanse()
    {
        activeDots.Clear();
        activeModifiers.RemoveAll(m => m.Amount < 0);
    }

    // Everything: DoTs, buffs, debuffs, cooldowns, lost turns, guard, revealed weakness.
    // Called on death and at the end of a fight.
    public void ClearEffects()
    {
        activeDots.Clear();
        activeModifiers.Clear();
        cooldowns.Clear();
        skipTurns = 0;
        guardTurns = 0;
        weaknessRevealed = false;
    }

    // Lost turns (shock, CONTROL abilities)

    public void SkipTurn(int turns = 1)
    {
        skipTurns = Mathf.Max(skipTurns, turns);
    }

    // Called by the FightManager right after ProcessTurnEffects().
    // True means this entity must skip its turn.
    public bool ConsumeSkipTurn()
    {
        if (skipTurns <= 0) return false;

        skipTurns--;
        return true;
    }

    // Returns true if the ability was new.
    protected bool AddAbility(Ability ability)
    {
        if (ability == null || abilities.Contains(ability)) return false;

        abilities.Add(ability);
        return true;
    }
}