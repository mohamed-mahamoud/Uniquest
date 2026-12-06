using System;
using System.Collections.Generic;

[Serializable]


public class EnemyData
{
    public string id, name, sprite;
    public bool isBoss;
    public int ailevel;
    public int levelOffset;

    public int hp, mp, attack, defense, speed, accuracy;
    public int xpReward, goldMin, goldMax;

    public int droprolls = 1;
    public float nothingChance;
    public List<DropEntry> drops = new();
    public List<string> abilityIds = new();
    public List<BossPhaseData> bossPhases = new();
}

[Serializable]
public class BossPhaseData
{
    public int triggerHealthPercent;
    public int healthPercentOnEnter = 100;
    public string phaseName;
    public string sprite;
    public int ailevel = 1;
    public List<string> abilityIds = new();
}
