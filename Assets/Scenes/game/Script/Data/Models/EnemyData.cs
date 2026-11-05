using System;
using System.Collections.Generic;

[Serializable]


public class EnemyData
{
    public string id, name, sprite;
    public bool isBoss;
    public int aiLevel;                 

    public int hp, mp, attack, defense, speed, accuracy;
    public int xpReward, goldMin, goldMax;

    public int dropRolls = 1;
    public float nothingChance;
    public List<DropEntry> drops = new();
}

