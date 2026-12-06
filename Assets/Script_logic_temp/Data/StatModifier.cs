using System;
using UnityEngine;

// A temporary change to one stat (+5 physical power for 3 turns, -3 speed for 2 turns...).
// Plain [Serializable] class: it shows up in the Inspector inside an Ability.
[Serializable]
public class StatModifier
{
    [SerializeField] private StatType stat;

    [Tooltip("Amount added to the stat. A BUFF ability forces it positive, a DEBUFF forces it negative.")]
    [SerializeField] private int amount = 5;

    [Tooltip("How many of the target's own turns it lasts.")]
    [SerializeField] private int turnsLeft = 3;

    [Tooltip("Off: applying it again refreshes the duration instead of adding a second one.")]
    [SerializeField] private bool canStack = false;

    public StatType Stat => stat;
    public int Amount => amount;
    public int TurnsLeft => turnsLeft;
    public bool CanStack => canStack;
    public bool IsExpired => turnsLeft <= 0;

    // Required by Unity's serialization.
    public StatModifier() { }

    public StatModifier(StatType stat, int amount, int turns, bool canStack)
    {
        this.stat = stat;
        this.amount = amount;
        this.turnsLeft = turns;
        this.canStack = canStack;
    }

    // Called once per turn of the target by Entity.ProcessTurnEffects().
    public void Tick()
    {
        if (turnsLeft > 0) turnsLeft--;
    }

    // The entity stores a copy so the Ability asset is never modified.
    public StatModifier Clone()
    {
        return new StatModifier(stat, amount, turnsLeft, canStack);
    }

    // Same modifier with a forced sign (+1 = buff, -1 = debuff).
    public StatModifier WithSign(int sign)
    {
        int signedAmount = Mathf.Abs(amount) * (sign < 0 ? -1 : 1);
        return new StatModifier(stat, signedAmount, turnsLeft, canStack);
    }
}