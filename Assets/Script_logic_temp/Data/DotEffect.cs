using System;
using UnityEngine;

// Damage over time (poison, bleed, burn, shock).
[Serializable]
public class DotEffect
{
    [SerializeField] private DotType dotType;
    [SerializeField] private int damagePerTurn = 5;
    [SerializeField] private int turnsLeft = 3;   // in the asset: starting duration
    [SerializeField] private bool canStack = false;
    [SerializeField, Range(0f, 1f)] private float applyChance = 1f;

    [Tooltip("SHOCK only: chance (0 to 1) that the target loses its turn.")]
    [SerializeField, Range(0f, 1f)] private float stunChance = 0.25f;

    private int ticksElapsed; // runtime only, used by BLEED

    public DotType DotType => dotType;
    public int DamagePerTurn => damagePerTurn;
    public int TurnsLeft => turnsLeft;
    public bool CanStack => canStack;
    public float ApplyChance => applyChance;

    // Required by Unity's serialization.
    public DotEffect() { }

    public DotEffect(string type, int damage, int turns, bool stack, float chance = 1f)
    {
        dotType = Enum.TryParse(type, true, out DotType parsed) ? parsed : DotType.POISON;
        damagePerTurn = Mathf.Max(1, damage);
        turnsLeft = Mathf.Max(1, turns);
        canStack = stack;
        applyChance = Mathf.Clamp01(chance);
    }

    // Copy constructor, used by Clone(). Runtime counters start at zero.
    private DotEffect(DotEffect other)
    {
        dotType = other.dotType;
        damagePerTurn = other.damagePerTurn;
        turnsLeft = other.turnsLeft;
        canStack = other.canStack;
        applyChance = other.applyChance;
        stunChance = other.stunChance;
    }

    // Called once per turn by Fighter.ProcessTurnEffects().
    // Each DotType behaves differently.
    public void Tick(Entity target)
    {
        if (target == null || turnsLeft <= 0) return;

        switch (dotType)
        {
            case DotType.POISON:
                // True damage: resistances don't help.
                target.TakeDamage(damagePerTurn, DamageType.TRUE_DAMAGE);
                break;

            case DotType.BLEED:
                // Physical damage that gets worse every turn.
                int bleedDamage = damagePerTurn + ticksElapsed;
                target.TakeDamage(bleedDamage, DamageType.PHYSICAL);
                Debug.Log($"[DotEffect] {target.Name} subit {bleedDamage} degats de saignement.");
                break;

            case DotType.BURN:
                // Magic damage: reduced by magic resistance.
                target.TakeDamage(damagePerTurn, DamageType.MAGIC);
                break;

            case DotType.SHOCK:
                // Magic damage, plus a chance to lose the turn.
                target.TakeDamage(damagePerTurn, DamageType.MAGIC);
                if (UnityEngine.Random.value < stunChance)
                    target.SkipTurn();
                break;
        }

        ticksElapsed++;
        turnsLeft--;
    }

    // Fighter.ApplyDot stores a copy so the Ability asset is never modified.
    public DotEffect Clone()
    {
        return new DotEffect(this);
    }
}