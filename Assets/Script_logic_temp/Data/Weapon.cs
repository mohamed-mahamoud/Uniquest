using UnityEngine;


// previous weapon back in the inventory. It cannot be used during a fight.
[CreateAssetMenu(fileName = "NewWeapon", menuName = "RPG/Weapon")]
public class Weapon : Item
{
    [Header("Bonus damage")]
    [SerializeField] private int physicalDamage = 5;
    [SerializeField] private int magicDamage = 0;

    [Header("Durability")]
    [Tooltip("Fights before it breaks (a broken weapon gives no bonus until repaired). 0 = never breaks.")]
    [SerializeField] private int maxDurability = 20;

    // Allies adds these to its PhysicalPower and MagicalPower.
    public int PhysicalDamage => physicalDamage;
    public int MagicDamage => magicDamage;
    public int MaxDurability => maxDurability;

    public void InitializeFromData(ItemData data)
    {
        physicalDamage = data.attackMax;
        magicDamage = 0;
    }

    // Total bonus: handy to compare two weapons in the UI.
    public int CalculateDamage()
    {
        return physicalDamage + magicDamage;
    }
}