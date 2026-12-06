using System;
using System.Collections.Generic;

[Serializable]
public class SaveData
{
    public int version = 1;
    public string saveDate;
    public string sceneName;
    public float posX, posY;
    public List<HeroSave> heroes = new List<HeroSave>();
    public List<string> items = new List<string>();

    // Added for drops, slot display and economy
    public int dropSeed;
    public float playTimeSeconds;
    public int gold;
}