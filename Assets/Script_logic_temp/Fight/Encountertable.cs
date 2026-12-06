using System.Collections.Generic;
using UnityEngine;

// What can attack the player in one kind of area
[CreateAssetMenu(fileName = "NewEncounterTable", menuName = "RPG/Encounter Table")]
public class EncounterTable : ScriptableObject
{
    [Header("Enemies of this area")]
    [SerializeField] private List<EnemyTemplate> templates = new List<EnemyTemplate>();

    [Header("Group size")]
    [SerializeField, Range(1, 4)] private int minEnemies = 1;
    [SerializeField, Range(1, 4)] private int maxEnemies = 1;

    [Header("Difficulty")]
    [Tooltip("Enemy level = party level + this (+/- the generator's variance). Use it to make an area harder.")]
    [SerializeField] private int levelOffset = 0;

    [Header("Frequency (steps walked between two fights)")]
    [SerializeField] private int minSteps = 15;
    [SerializeField] private int maxSteps = 40;

    public IReadOnlyList<EnemyTemplate> Templates => templates;
    public int MinEnemies => minEnemies;
    public int MaxEnemies => maxEnemies;
    public int LevelOffset => levelOffset;
    public int MinSteps => minSteps;
    public int MaxSteps => maxSteps;
}