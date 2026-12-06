using System;

[Serializable]
public class ItemData
{
    public string id, name, type, rarity,sprite,description;
    public bool shopOnly;
    public bool startingGear;
    public int price;
    
    public int hpMin, hpMax;
    public int attackMin, attackMax;
    public int defenseMin, defenseMax;
    public int speedMin, speedMax;
    public float critMin, critMax;
}
    
