using System;
using System.Collections.Generic;
using UnityEngine;

// Player-controlled entity: gains experience, levels up, equips a weapon.
[System.Serializable]
public class Allies : Entity
{
    [Header("Character data")]
    [SerializeField] private string characterId;
    [Header("Progression")]
    [SerializeField] private int experience;
    [SerializeField] private int experienceToNextLevel = 100;
    private CharacterGrowthData growth;
    private int growthBaseLevel = 1;
    private int growthBaseMaxHealth;
    private int growthBaseMaxMana;
    private int growthBaseSpeed;
    private int growthBasePhysicalPower;
    private int growthBaseMagicalPower;
    private int growthBasePhysicalDefense;
    private int growthBaseMagicalDefense;

    [Header("Mana")]
    [SerializeField, Min(0)] private int maxMana = 100;
    [SerializeField, Min(0)] private int manaRegenerationPerTurn = 10;

    [Header("Equipment")]
    [SerializeField] private Weapon equippedWeapon;
    [SerializeField] private Shield equippedShield;
    [SerializeField] private Anneau equippedRing;
    [SerializeField] private Amulet equippedAmulet;

    [Header("JSON abilities")]
    [SerializeField] private List<string> abilityIds = new List<string>();

    public int Experience => experience;
    public string CharacterId => characterId;
    public int ExperienceToNextLevel => experienceToNextLevel;
    public Weapon EquippedWeapon => equippedWeapon;
    public Shield EquippedShield => equippedShield;
    public Anneau EquippedRing => equippedRing;
    public Amulet EquippedAmulet => equippedAmulet;
    public IReadOnlyList<string> AbilityIds => abilityIds;

    public override int MaxHealth
        => base.MaxHealth + (equippedAmulet != null ? equippedAmulet.HealthBonus : 0);

    private int mana;
    public int MaxMana => maxMana;
    public int Mana => mana;
    public int ManaRegenerationPerTurn => manaRegenerationPerTurn;

    // For the UI level-up popup
    public event Action<Allies> OnLevelUp;

    protected override void Awake()
    {
        base.Awake();
        if (growth == null)
            growth = CreateDefaultGrowth();
        CaptureGrowthBaseStats();
    }

    // The weapon's damage is added to the base power. 
    public override int PhysicalPower
        => base.PhysicalPower
           + (equippedWeapon != null ? equippedWeapon.PhysicalDamage : 0)
           + (equippedRing != null ? equippedRing.PhysicalPowerBonus : 0)
           + (equippedAmulet != null ? equippedAmulet.PhysicalPowerBonus : 0);

    public override int MagicalPower
        => base.MagicalPower
           + (equippedWeapon != null ? equippedWeapon.MagicDamage : 0)
           + (equippedRing != null ? equippedRing.MagicalPowerBonus : 0)
           + (equippedAmulet != null ? equippedAmulet.MagicalPowerBonus : 0);

    public override int PhysicalDefense
        => base.PhysicalDefense
           + (equippedShield != null ? equippedShield.PhysicalDefenseBonus : 0)
           + (equippedRing != null ? equippedRing.PhysicalDefenseBonus : 0)
           + (equippedAmulet != null ? equippedAmulet.PhysicalDefenseBonus : 0);

    public override int MagicalDefense
        => base.MagicalDefense
           + (equippedShield != null ? equippedShield.MagicalDefenseBonus : 0)
           + (equippedRing != null ? equippedRing.MagicalDefenseBonus : 0)
           + (equippedAmulet != null ? equippedAmulet.MagicalDefenseBonus : 0);

    public override int Speed
        => base.Speed
           + (equippedShield != null ? equippedShield.SpeedBonus : 0)
           + (equippedRing != null ? equippedRing.SpeedBonus : 0)
           + (equippedAmulet != null ? equippedAmulet.SpeedBonus : 0);

    public override float CriticalChance
        => Mathf.Clamp01(
            (equippedWeapon != null ? equippedWeapon.CritMax : 0f) +
            (equippedRing != null ? (float)equippedRing.CriticalChanceBonus : 0f));

    // initializes a new hero with the given stats and abilities. Called by the GameData on game start.
    public void Initialize(string entityName, int level, int maxHealth, int speed,
                           int physicalPower, int magicalPower,
                           int physicalDefense, int magicalDefense,
                           List<Ability> startingAbilities = null,
                           int maxMana = 100,
                           List<string> startingAbilityIds = null)
    {
        Initialize(string.Empty, entityName, level, maxHealth, maxMana, speed,
                   physicalPower, magicalPower, physicalDefense, magicalDefense,
                   startingAbilities, startingAbilityIds);
    }

    public void Initialize(string characterId, string entityName, int level,
                           int maxHealth, int maxMana, int speed,
                           int physicalPower, int magicalPower,
                           int physicalDefense, int magicalDefense,
                           List<Ability> startingAbilities = null,
                           List<string> startingAbilityIds = null)
    {
        this.characterId = characterId;
        this.entityName = entityName;
        this.level = level;
        this.maxHealth = maxHealth;
        this.health = maxHealth;
        this.speed = speed;
        this.physicalPower = physicalPower;
        this.magicalPower = magicalPower;
        this.physicalDefense = physicalDefense;
        this.magicalDefense = magicalDefense;
        this.maxMana = Mathf.Max(0, maxMana);
        mana = this.maxMana;

        abilities = startingAbilities != null
            ? new List<Ability>(startingAbilities)
            : new List<Ability>();
        abilityIds = startingAbilityIds != null
            ? new List<string>(startingAbilityIds)
            : new List<string>();
        growth = CreateDefaultGrowth();
        CaptureGrowthBaseStats();

        equippedWeapon = null;
        equippedShield = null;
        equippedRing = null;
        equippedAmulet = null;
        experience = 0;
        experienceToNextLevel = 100;
        ClearEffects();
    }

    public void SetGrowth(CharacterGrowthData characterGrowth)
    {
        growth = characterGrowth ?? CreateDefaultGrowth();
        CaptureGrowthBaseStats();
    }

    public bool CanSpendMana(int amount)
    {
        return amount >= 0 && mana >= amount;
    }

    public bool SpendMana(int amount)
    {
        if (!CanSpendMana(amount)) return false;

        mana -= amount;
        return true;
    }

    public void RestoreMana()
    {
        mana = maxMana;
    }

    public void RegenerateMana()
    {
        if (manaRegenerationPerTurn <= 0) return;

        mana = Mathf.Min(maxMana, mana + manaRegenerationPerTurn);
    }


    // Called by the BattleManager after a victory.
    public void GainExperience(int amount)
    {
        if (amount <= 0) return;

        experience += amount;

        // A big reward can give several levels at once.
        while (experience >= experienceToNextLevel)
            LevelUp();
    }

    public void LevelUp()
    {
        if (experience < experienceToNextLevel) return;

        bool wasDefeated = IsDefeated();
        experience -= experienceToNextLevel;
        experienceToNextLevel = Mathf.RoundToInt(experienceToNextLevel * 1.5f);

        level++;
        ApplyGrowthForCurrentLevel();
        if (!wasDefeated)
            health = MaxHealth;
        UnlockAvailableAbilities();

        OnLevelUp?.Invoke(this);
    }

    public void UnlockAbility(Ability ability)
    {
        AddAbility(ability);
    }

    public void LoadAbilitiesFromJson()
    {
        UnlockAvailableAbilities();
    }

    private void UnlockAvailableAbilities()
    {
        if (abilityIds == null) return;

        foreach (string abilityId in abilityIds)
        {
            if (string.IsNullOrWhiteSpace(abilityId))
                continue;

            AbilityData data = GameData.GetAbility(abilityId);
            if (data == null || data.levelRequired > level)
                continue;

            bool alreadyKnown = abilities.Exists(known =>
                known != null && known.AbilityName == data.name);
            if (alreadyKnown)
                continue;

            Ability ability = AbilityFactory.Create(data);
            if (ability != null)
                AddAbility(ability);
        }
    }

    private void CaptureGrowthBaseStats()
    {
        growthBaseLevel = Mathf.Max(1, level);
        growthBaseMaxHealth = maxHealth;
        growthBaseMaxMana = maxMana;
        growthBaseSpeed = speed;
        growthBasePhysicalPower = physicalPower;
        growthBaseMagicalPower = magicalPower;
        growthBasePhysicalDefense = physicalDefense;
        growthBaseMagicalDefense = magicalDefense;
    }

    private static CharacterGrowthData CreateDefaultGrowth()
    {
        return new CharacterGrowthData
        {
            hp = 10,
            attack = 2,
            magicAttack = 2,
            defense = 1,
            magicDefense = 1
        };
    }

    private void ApplyGrowthForCurrentLevel()
    {
        int levelsGained = Mathf.Max(0, level - growthBaseLevel);
        maxHealth = Mathf.Max(1, growthBaseMaxHealth +
            Mathf.RoundToInt(growth.hp * levelsGained));
        maxMana = Mathf.Max(0, growthBaseMaxMana +
            Mathf.RoundToInt(growth.mp * levelsGained));
        speed = growthBaseSpeed +
            Mathf.RoundToInt(growth.speed * levelsGained);
        physicalPower = growthBasePhysicalPower +
            Mathf.RoundToInt(growth.attack * levelsGained);
        magicalPower = growthBaseMagicalPower +
            Mathf.RoundToInt(growth.magicAttack * levelsGained);
        physicalDefense = growthBasePhysicalDefense +
            Mathf.RoundToInt(growth.defense * levelsGained);
        magicalDefense = growthBaseMagicalDefense +
            Mathf.RoundToInt(growth.magicDefense * levelsGained);
    }

     public Weapon EquipWeapon(Weapon weapon)
    {
        Weapon previous = equippedWeapon;
        equippedWeapon = weapon;
        return previous;
    }

    public Shield EquipShield(Shield shield)
    {
        Shield previous = equippedShield;
        equippedShield = shield;
        return previous;
    }

    public Anneau EquipRing(Anneau ring)
    {
        Anneau previous = equippedRing;
        equippedRing = ring;
        return previous;
    }

    public Amulet EquipAmulet(Amulet amulet)
    {
        Amulet previous = equippedAmulet;
        equippedAmulet = amulet;
        return previous;
    }

    //save et load
    public HeroSave ExportSave()
    {
        return new HeroSave
        {
            heroName = entityName,
            level = level,
            experience = experience,
            experienceToNextLevel = experienceToNextLevel,
            maxHealth = maxHealth,
            health = health,
            speed = speed,
            physicalPower = physicalPower,
            magicalPower = magicalPower,
            physicalDefense = physicalDefense,
            magicalDefense = magicalDefense,
            weaponId = equippedWeapon != null ? equippedWeapon.Id : "",
            shieldId = equippedShield != null ? equippedShield.Id : "",
            ringId = equippedRing != null ? equippedRing.Id : "",
            amuletId = equippedAmulet != null ? equippedAmulet.Id : ""
        };
    }

    public void ImportSave(HeroSave s)
    {
        level = Mathf.Max(1, s.level);
        experience = s.experience;
        experienceToNextLevel = Mathf.Max(1, s.experienceToNextLevel);
        ApplyGrowthForCurrentLevel();
        mana = maxMana;

        equippedWeapon = null;
        if (!string.IsNullOrEmpty(s.weaponId))
        {
            ItemData data = GameData.GetItem(s.weaponId); // logge l'erreur si inconnu
            if (data != null) equippedWeapon = ItemFactory.Create(data) as Weapon;
        }
        if (equippedWeapon == null)
            equippedWeapon = CreateStartingEquipment<Weapon>("Weapon");

        equippedShield = null;
        if (!string.IsNullOrEmpty(s.shieldId))
        {
            ItemData data = GameData.GetItem(s.shieldId);
            if (data != null) equippedShield = ItemFactory.Create(data) as Shield;
        }
        if (equippedShield == null)
            equippedShield = CreateStartingEquipment<Shield>("Shield");

        equippedRing = null;
        if (!string.IsNullOrEmpty(s.ringId))
        {
            ItemData data = GameData.GetItem(s.ringId);
            if (data != null) equippedRing = ItemFactory.Create(data) as Anneau;
        }
        if (equippedRing == null)
            equippedRing = CreateStartingEquipment<Anneau>("Ring", "Anneau");

        equippedAmulet = null;
        if (!string.IsNullOrEmpty(s.amuletId))
        {
            ItemData data = GameData.GetItem(s.amuletId);
            if (data != null) equippedAmulet = ItemFactory.Create(data) as Amulet;
        }
        if (equippedAmulet == null)
            equippedAmulet = CreateStartingEquipment<Amulet>("Amulet");

        health = Mathf.Clamp(s.health, 0, MaxHealth);
        UnlockAvailableAbilities();
        ClearEffects(); // pas de buffs
    }

    private static T CreateStartingEquipment<T>(string itemType, string alternateType = null)
        where T : Item
    {
        foreach (ItemData data in GameData.AllItems())
        {
            if (data == null || !data.startingGear)
                continue;

            bool matchesType =
                string.Equals(data.type, itemType, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(data.type, alternateType, StringComparison.OrdinalIgnoreCase);
            if (matchesType)
                return ItemFactory.Create(data) as T;
        }

        return null;
    }


}       