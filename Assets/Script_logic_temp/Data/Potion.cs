using UnityEngine;

[CreateAssetMenu(fileName = "NewPotion", menuName = "RPG/Potion")]
public class Potion : Item
{
    [Header("Healing")]
    [SerializeField] private int healAmount ;

    public int HealAmount => healAmount;

    public void InitializeFromData(ItemData data)
    {
        healAmount = data.hpMax;
    }

    public override bool UsableInFight => true;

    public override bool CanUse(Entity target)
    {
        return target is Allies ally && !ally.IsDefeated() && ally.Health < ally.MaxHealth;
    }

    public override bool Use(Entity target)
    {
        if (!(target is Allies ally) || !CanUse(target))
        {
            Debug.LogWarning("Potion use failed: target is invalid or already at full health.");
            return false;
        }

        ally.Heal(healAmount);
        return true;
    }
}
