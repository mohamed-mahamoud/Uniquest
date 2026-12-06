using System;
using UnityEngine;

public static class AbilityFactory
{
    public static Ability Create(AbilityData data)
    {
        if (data == null)
            throw new ArgumentNullException(nameof(data));

        Ability ability = ScriptableObject.CreateInstance<Ability>();
        ability.Initialize(data);
        ability.name = data.name;
        return ability;
    }

    public static Ability Create(string id)
    {
        AbilityData data = GameData.GetAbility(id);
        return data == null ? null : Create(data);
    }
}
