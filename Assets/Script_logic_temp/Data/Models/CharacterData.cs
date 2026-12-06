using System;
using System.Collections.Generic;

[Serializable]
public class CharacterGrowthData
{
    public float hp;
    public float mp;
    public float attack;
    public float defense;
    public float magicAttack;
    public float magicDefense;
    public float speed;
}

[Serializable]
public class CharacterData
{
    public string id;
    public string name;
    public string sprite;
    public bool isHero;
    public int joinLevel = 1;
    public string role;
    public int hp;
    public int mp;
    public int attack;
    public int defense;
    public int magicAttack;
    public int magicDefense;
    public int speed;
    public int accuracy;
    public CharacterGrowthData growth;
    public List<string> abilityIds = new List<string>();
}
