using System;

[Serializable]
public class AbilityData
{
    public string id;
    public string name;
    public string description;
    public int levelRequired = 1;
    public int cooldown;
    public int manaCost;
    public string effectType = "DAMAGE";
    public string targetType = "SingleEnemy";
    public string damageType = "PHYSICAL";
    public int damage;
    public int effectValue;
    public int controlTurns = 1;
    public int revivePercent = 50;
    public bool revealsWeakness;
    public int lifestealPercent;
    public int selfDamagePercent;
    public bool hasDotEffect;
    public string dotType = "POISON";
    public int dotDamage = 5;
    public int dotTurns = 3;
    public bool dotCanStack;
    public float dotApplyChance = 1f;
}
