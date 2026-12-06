using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewAbility", menuName = "RPG/Ability")]
public class Ability : ScriptableObject
{
    [Header("Identity")]
    [SerializeField] private string abilityName;
    [TextArea]
    [SerializeField] private string description;
    [SerializeField] private int levelRequired = 1;

    [Tooltip("0 = usable every turn. 3 = usable again on the user's 3rd turn after. " +
             "Cooldowns reset after each fight, so 99 = once per fight.")]
    [SerializeField] private int cooldown = 0;

    [Tooltip("Mana required to use this ability.")]
    [SerializeField] private int manaCost = 0;

    [Header("Effect")]
    [Tooltip("DAMAGE, HEAL, BUFF, DEBUFF, CONTROL (target loses turns), SUPPORT (removes DoTs and debuffs), " +
             "PROTECT (the user takes the hits aimed at its allies), REVIVE (brings back a fallen ally).")]
    [SerializeField] private AbilityType effectType = AbilityType.DAMAGE;
    [SerializeField] private TargetType targetType = TargetType.SingleEnemy;

    [Tooltip("DAMAGE: PHYSICAL uses PhysicalPower, MAGIC uses MagicalPower, TRUE_DAMAGE ignores defense.")]
    [SerializeField] private DamageType damageType = DamageType.PHYSICAL;

    [Tooltip("DAMAGE: base damage, added to the user's power.")]
    [SerializeField] private int damage = 10;

    [Tooltip("HEAL: base amount healed, added to the user's MagicalPower.")]
    [SerializeField] private int effectValue = 0;

    [Tooltip("BUFF / DEBUFF / PROTECT: which stats change, by how much, for how long. " +
             "Several entries = several stats (a blessing). A BUFF forces them positive, a DEBUFF negative.")]
    [SerializeField] private List<StatModifier> statModifiers = new List<StatModifier>();

    [Tooltip("CONTROL: turns the target loses. PROTECT: turns the user keeps guarding.")]
    [SerializeField] private int controlTurns = 1;

    [Tooltip("REVIVE: share of max health the ally comes back with (50 = half).")]
    [SerializeField] private int revivePercent = 50;

    [Header("Extras")]
    [Tooltip("Reveals the target's weakness (shown to the player).")]
    [SerializeField] private bool revealsWeakness = false;

    [Tooltip("DAMAGE: the user heals this % of the damage dealt (drain).")]
    [SerializeField, Range(0, 100)] private int lifestealPercent = 0;

    [Tooltip("The user loses this % of its max health after using the ability (true damage). " +
             "Can defeat the user: that is the risk.")]
    [SerializeField, Range(0, 100)] private int selfDamagePercent = 0;

    [Header("Damage over time (optional)")]
    [Tooltip("Tick this to apply the DoT below. Unity never leaves a serializable class empty, so a checkbox is needed.")]
    [SerializeField] private bool hasDotEffect = false;
    [SerializeField] private DotEffect dotEffect;

    public string AbilityName => abilityName;
    public string Description => description;
    public int LevelRequired => levelRequired;
    public int Cooldown => cooldown;
    public int ManaCost => Mathf.Max(0, manaCost);
    public AbilityType EffectType => effectType;
    public TargetType TargetType => targetType;
    public DamageType DamageType => damageType;
    public int Damage => damage;
    public int EffectValue => effectValue;
    public IReadOnlyList<StatModifier> StatModifiers => statModifiers;
    public int ControlTurns => controlTurns;
    public int RevivePercent => revivePercent;
    public bool RevealsWeakness => revealsWeakness;
    public int LifestealPercent => lifestealPercent;
    public int SelfDamagePercent => selfDamagePercent;

    public DotEffect DotEffect => hasDotEffect ? dotEffect : null;

    public void Initialize(AbilityData data)
    {
        if (data == null)
            throw new System.ArgumentNullException(nameof(data));

        abilityName = data.name;
        description = data.description;
        levelRequired = Mathf.Max(1, data.levelRequired);
        cooldown = Mathf.Max(0, data.cooldown);
        manaCost = Mathf.Max(0, data.manaCost);
        effectType = ParseEnum(data.effectType, AbilityType.DAMAGE);
        targetType = ParseEnum(data.targetType, TargetType.SingleEnemy);
        damageType = ParseEnum(data.damageType, DamageType.PHYSICAL);
        damage = data.damage;
        effectValue = data.effectValue;
        controlTurns = Mathf.Max(1, data.controlTurns);
        revivePercent = Mathf.Clamp(data.revivePercent, 1, 100);
        revealsWeakness = data.revealsWeakness;
        lifestealPercent = Mathf.Clamp(data.lifestealPercent, 0, 100);
        selfDamagePercent = Mathf.Clamp(data.selfDamagePercent, 0, 100);
        hasDotEffect = data.hasDotEffect;
        dotEffect = hasDotEffect
            ? new DotEffect(data.dotType, data.dotDamage, data.dotTurns, data.dotCanStack, data.dotApplyChance)
            : null;
    }

    private static T ParseEnum<T>(string value, T fallback) where T : struct
    {
        T parsed;
        return Enum.TryParse<T>(value, true, out parsed) ? parsed : fallback;
    }

    // Healing, buffs, cleansing, guarding and reviving help allies.
    public bool IsSupport()
    {
        return effectType == AbilityType.HEAL
            || effectType == AbilityType.BUFF
            || effectType == AbilityType.SUPPORT
            || effectType == AbilityType.PROTECT
            || effectType == AbilityType.REVIVE;
    }

    // Called by the FightManager for each target.
    public void Use(Entity user, Entity target)
    {
        if (user == null || target == null) return;

        // REVIVE is the only effect that aims at a defeated entity.
        if (effectType == AbilityType.REVIVE)
        {
            if (target.IsDefeated())
                target.Revive(revivePercent);
            return;
        }

        if (target.IsDefeated()) return;

        if (revealsWeakness)
            target.RevealWeakness();

        switch (effectType)
        {
            case AbilityType.DAMAGE:
            {
                int dealt = user.DealDamage(target, damage + PowerOf(user), damageType);
                if (lifestealPercent > 0 && dealt > 0)
                    user.Heal(dealt * lifestealPercent / 100);
                break;
            }

            case AbilityType.HEAL:
                target.Heal(effectValue + user.MagicalPower);
                break;

            case AbilityType.BUFF:
                ApplyModifiers(target, +1);
                break;

            case AbilityType.DEBUFF:
                ApplyModifiers(target, -1);
                break;

            case AbilityType.CONTROL:
                target.SkipTurn(controlTurns);
                break;

            case AbilityType.SUPPORT:
                target.Cleanse();
                break;

            case AbilityType.PROTECT:
                user.StartGuarding(controlTurns);
                ApplyModifiers(user, +1);   // "strong defense": the modifiers go on the guardian
                break;
        }

        // Harmful abilities can also apply a DoT (poison dart, flame strike...).
        if (DotEffect != null && !IsSupport())
        {
            if (UnityEngine.Random.value < DotEffect.ApplyChance)
            {
                target.ApplyDot(DotEffect);
                Debug.Log($"[Ability] {AbilityName} applique {DotEffect.DotType} a {target.Name}.");
            }
            else
            {
                Debug.Log($"[Ability] {AbilityName} n'applique pas {DotEffect.DotType} a {target.Name}.");
            }
        }
    }

    // Called by the FightManager ONCE per use (not once per target).
    public void ApplyRecoil(Entity user)
    {
        if (selfDamagePercent <= 0 || user == null || user.IsDefeated()) return;

        int recoil = Mathf.Max(1, user.MaxHealth * selfDamagePercent / 100);
        user.TakeDamage(recoil, DamageType.TRUE_DAMAGE);
    }

    private void ApplyModifiers(Entity who, int sign)
    {
        foreach (StatModifier modifier in statModifiers)
        {
            if (modifier != null)
                who.ApplyModifier(modifier.WithSign(sign));
        }
    }

    private int PowerOf(Entity user)
    {
        switch (damageType)
        {
            case DamageType.PHYSICAL: return user.PhysicalPower;
            case DamageType.MAGIC:    return user.MagicalPower;
            default:                  return 0;   // TRUE_DAMAGE: flat damage
        }
    }
}