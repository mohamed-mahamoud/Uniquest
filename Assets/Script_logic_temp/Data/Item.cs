using UnityEngine;

// Base class for everything the player can own: potions, weapon
[CreateAssetMenu(fileName = "NewItem", menuName = "RPG/Item")]
public class Item : ScriptableObject
{
    [SerializeField] private string itemId;
    [SerializeField] private string itemName;
    [SerializeField] private string itemType;
    [SerializeField] private string itemRarity;
    [SerializeField] private string spriteName;
    [TextArea]
    [SerializeField] private string description;
    [SerializeField] private Sprite icon;
    [SerializeField] private bool shopOnly;
    [SerializeField] private bool startingGear;
    [SerializeField] private int price;
    [SerializeField] private int hpMin;
    [SerializeField] private int hpMax;
    [SerializeField] private int attackMin;
    [SerializeField] private int attackMax;
    [SerializeField] private int defenseMin;
    [SerializeField] private int defenseMax;
    [SerializeField] private int speedMin;
    [SerializeField] private int speedMax;
    [SerializeField] private float critMin;
    [SerializeField] private float critMax;

    public string Id => itemId;
    public string ItemName => itemName;
    public string Type => itemType;
    public string Rarity => itemRarity;
    public string SpriteName => spriteName;
    public string Description => description;
    public Sprite Icon => icon;
    public bool ShopOnly => shopOnly;
    public bool StartingGear => startingGear;
    public int Price => price;
    public int HpMin => hpMin;
    public int HpMax => hpMax;
    public int AttackMin => attackMin;
    public int AttackMax => attackMax;
    public int DefenseMin => defenseMin;
    public int DefenseMax => defenseMax;
    public int SpeedMin => speedMin;
    public int SpeedMax => speedMax;
    public float CritMin => critMin;
    public float CritMax => critMax;

    public void Initialize(ItemData data)
    {
        if (data == null)
        {
            throw new System.ArgumentNullException(nameof(data));
        }

        itemId = data.id;
        itemName = data.name;
        itemType = data.type;
        itemRarity = data.rarity;
        spriteName = data.sprite;
        description = data.description;
        shopOnly = data.shopOnly;
        startingGear = data.startingGear;
        price = data.price;
        hpMin = data.hpMin;
        hpMax = data.hpMax;
        attackMin = data.attackMin;
        attackMax = data.attackMax;
        defenseMin = data.defenseMin;
        defenseMax = data.defenseMax;
        speedMin = data.speedMin;
        speedMax = data.speedMax;
        critMin = data.critMin;
        critMax = data.critMax;

        icon = Resources.Load<Sprite>("Items/" + data.sprite);

        if (icon == null)
            Debug.LogWarning($"Sprite introuvable pour '{data.name}' : Resources/Items/{data.sprite}");
    }

    // Can this item be used during a fight? (potions yes, weapons no)
    public virtual bool UsableInFight => false;

    // Does using it on this target make sense right now?
    public virtual bool CanUse(Entity target)
    {
        return false;
    }

    // Uses the item on a target.
    // Returns true if the item is CONSUMED 
    public virtual bool Use(Entity target)
    {
        return false;
    }
}

[CreateAssetMenu(fileName = "NewShield", menuName = "RPG/Shield")]
public class Shield : Item
{
    [SerializeField] private int physicalDefenseBonus;
    [SerializeField] private int magicalDefenseBonus;
    [SerializeField] private int speedBonus;

    public int PhysicalDefenseBonus => physicalDefenseBonus;
    public int MagicalDefenseBonus => magicalDefenseBonus;
    public int SpeedBonus => speedBonus;

    public void InitializeFromData(ItemData data)
    {
        physicalDefenseBonus = data.defenseMax;
        magicalDefenseBonus = 0;
        speedBonus = data.speedMax;
    }
}

[CreateAssetMenu(fileName = "NewAmulet", menuName = "RPG/Amulet")]
public class Amulet : Item
{
    [SerializeField] private int healthBonus;
    [SerializeField] private int physicalPowerBonus;
    [SerializeField] private int magicalPowerBonus;
    [SerializeField] private int physicalDefenseBonus;
    [SerializeField] private int magicalDefenseBonus;
    [SerializeField] private int speedBonus;

    public int HealthBonus => healthBonus;
    public int PhysicalPowerBonus => physicalPowerBonus;
    public int MagicalPowerBonus => magicalPowerBonus;
    public int PhysicalDefenseBonus => physicalDefenseBonus;
    public int MagicalDefenseBonus => magicalDefenseBonus;
    public int SpeedBonus => speedBonus;

    public void InitializeFromData(ItemData data)
    {
        healthBonus = data.hpMax;
        physicalPowerBonus = data.attackMax;
        magicalPowerBonus = 0;
        physicalDefenseBonus = data.defenseMax;
        magicalDefenseBonus = 0;
        speedBonus = data.speedMax;
    }
}