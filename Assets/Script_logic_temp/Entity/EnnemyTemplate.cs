using System.Collections.Generic;
using UnityEngine;


[CreateAssetMenu(fileName = "NewEnemyTemplate", menuName = "RPG/Enemy Template")]
public class EnemyTemplate : ScriptableObject
{
    [Header("Identity")]
    [SerializeField] private string enemyId;
    [SerializeField] private string enemyName = "Enemy";
    [SerializeField] private string spriteName;
    [SerializeField] private bool isBoss;
    [SerializeField] private int aiLevel;
    [SerializeField] private Enemies prefab;

    [Header("Stats at level 1")]
    [SerializeField] private int baseHealth = 50;
    [SerializeField] private int baseMana;
    [SerializeField] private int baseSpeed = 10;
    [SerializeField] private int baseAccuracy;
    [SerializeField] private int basePhysicalPower = 8;
    [SerializeField] private int baseMagicalPower = 4;
    [SerializeField] private int basePhysicalDefense = 2;
    [SerializeField] private int baseMagicalDefense = 1;

    [Header("Growth per level")]
    [SerializeField] private int healthPerLevel = 10;
    [SerializeField] private int speedPerLevel = 1;
    [SerializeField] private int powerPerLevel = 2;     // physical and magical power
    [SerializeField] private int defensePerLevel = 1;   // physical and magical defense

    [Header("Abilities")]
    [Tooltip("The generator picks some of these, among the ones allowed by the enemy's level.")]
    [SerializeField] private List<Ability> abilityPool = new List<Ability>();
    [SerializeField] private int maxAbilities = 3;

    [Header("Weakness")]
    [Tooltip("Takes extra damage from one damage type. The player only sees it once it is revealed (Lyra).")]
    [SerializeField] private bool hasWeakness = false;
    [SerializeField] private DamageType weakness = DamageType.MAGIC;
    [Tooltip("0.25 = +25% damage taken from the weakness type.")]
    [SerializeField, Range(0f, 1f)] private float weaknessBonus = 0.25f;

    [Header("Rewards and loot")]
    [SerializeField] private int experienceReward;
    [SerializeField] private int goldMin;
    [SerializeField] private int goldMax;
    [SerializeField] private int dropRolls = 1;
    [SerializeField, Range(0f, 1f)] private float nothingChance;
    [SerializeField] private List<DropEntry> drops = new List<DropEntry>();

    public string Id => enemyId;
    public string EnemyName => enemyName;
    public string SpriteName => spriteName;
    public bool IsBoss => isBoss;
    public int AiLevel => aiLevel;
    public Enemies Prefab => prefab;

    public int BaseHealth => baseHealth;
    public int BaseMana => baseMana;
    public int BaseSpeed => baseSpeed;
    public int BaseAccuracy => baseAccuracy;
    public int BasePhysicalPower => basePhysicalPower;
    public int BaseMagicalPower => baseMagicalPower;
    public int BasePhysicalDefense => basePhysicalDefense;
    public int BaseMagicalDefense => baseMagicalDefense;

    public int HealthPerLevel => healthPerLevel;
    public int SpeedPerLevel => speedPerLevel;
    public int PowerPerLevel => powerPerLevel;
    public int DefensePerLevel => defensePerLevel;

    public IReadOnlyList<Ability> AbilityPool => abilityPool;
    public int MaxAbilities => maxAbilities;
    public bool HasWeakness => hasWeakness;
    public DamageType Weakness => weakness;
    public float WeaknessBonus => weaknessBonus;
    public int ExperienceReward => experienceReward;
    public int GoldMin => goldMin;
    public int GoldMax => goldMax;
    public int DropRolls => dropRolls;
    public float NothingChance => nothingChance;
    public IReadOnlyList<DropEntry> Drops => drops;

    public void Initialize(EnemyData data)
    {
        if (data == null)
        {
            throw new System.ArgumentNullException(nameof(data));
        }

        enemyId = data.id;
        enemyName = data.name;
        spriteName = data.sprite;
        isBoss = data.isBoss;
        aiLevel = data.ailevel;
        baseHealth = data.hp;
        baseMana = data.mp;
        baseSpeed = data.speed;
        baseAccuracy = data.accuracy;
        basePhysicalPower = data.attack;
        baseMagicalPower = 0;
        basePhysicalDefense = data.defense;
        baseMagicalDefense = 0;
        experienceReward = data.xpReward;
        goldMin = data.goldMin;
        goldMax = data.goldMax;
        dropRolls = data.droprolls;
        nothingChance = data.nothingChance;
        drops = data.drops != null
            ? new List<DropEntry>(data.drops)
            : new List<DropEntry>();
    }
}