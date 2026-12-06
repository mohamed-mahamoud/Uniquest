using UnityEngine;


[CreateAssetMenu(fileName = "NewAnneau", menuName = "RPG/Anneau")]
public class Anneau: Item
{
    [Header("Bonus")]
    [SerializeField] private int physicalPowerBonus = 0;
    [SerializeField] private int magicalPowerBonus = 0;
    [SerializeField] private int physicalDefenseBonus = 0;
    [SerializeField] private int magicalDefenseBonus = 0;
    [SerializeField] private int speedBonus = 0;
    [SerializeField] private double criticalChanceBonus = 0.0;


    public int PhysicalPowerBonus => physicalPowerBonus;
    public int MagicalPowerBonus => magicalPowerBonus;
    public int PhysicalDefenseBonus => physicalDefenseBonus;
    public int MagicalDefenseBonus => magicalDefenseBonus;
    public int SpeedBonus => speedBonus;
    public double CriticalChanceBonus => criticalChanceBonus;

    public void InitializeFromData(ItemData data)
    {
        physicalPowerBonus = data.attackMax;
        magicalPowerBonus = 0;
        physicalDefenseBonus = data.defenseMax;
        magicalDefenseBonus = 0;
        speedBonus = data.speedMax;
        criticalChanceBonus = data.critMax;
    }
}
