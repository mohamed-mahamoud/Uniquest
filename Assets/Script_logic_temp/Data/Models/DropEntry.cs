using System;
using UnityEngine;


[Serializable]
public class DropEntry
{
    public string itemId;
    public float dropChance;
    public int minQuantity = 1, maxQuantity = 1;
    public int weight = 1;
}