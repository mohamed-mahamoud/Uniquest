public struct BattleAction
{
    public Ability Ability;
    public Entity Target;
 
    public BattleAction(Ability ability, Entity target)
    {
        Ability = ability;
        Target = target;
    }
}
