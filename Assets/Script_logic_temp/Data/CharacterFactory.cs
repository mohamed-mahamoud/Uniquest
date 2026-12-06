using System;
using System.Collections.Generic;
using UnityEngine;

public static class CharacterFactory
{
    public static Allies Create(string id, Transform parent = null)
    {
        CharacterData data = GameData.GetCharacter(id);
        if (data == null)
            return null;

        GameObject characterObject = new GameObject(data.name);
        if (parent != null)
            characterObject.transform.SetParent(parent);

        Allies ally = characterObject.AddComponent<Allies>();
        Configure(ally, data);
        return ally;
    }

    public static void Configure(Allies ally, CharacterData data)
    {
        if (ally == null)
            throw new ArgumentNullException(nameof(ally));
        if (data == null)
            throw new ArgumentNullException(nameof(data));

        List<Ability> abilities = new List<Ability>();
        if (data.abilityIds == null)
        {
            Debug.LogError($"[CharacterFactory] {data.id} ne contient aucune liste 'abilityIds'.");
        }
        else foreach (string abilityId in data.abilityIds)
        {
            if (string.IsNullOrWhiteSpace(abilityId))
                continue;

            AbilityData abilityData = GameData.GetAbility(abilityId);
            if (abilityData == null)
            {
                Debug.LogWarning($"[CharacterFactory] Capacité introuvable : '{abilityId}'.");
                continue;
            }

            if (abilityData.levelRequired > Mathf.Max(1, data.joinLevel))
                continue;

            Ability ability = AbilityFactory.Create(abilityData);
            if (ability != null)
                abilities.Add(ability);
        }

        ally.Initialize(
            data.id,
            data.name,
            Mathf.Max(1, data.joinLevel),
            data.hp,
            data.mp,
            data.speed,
            data.attack,
            data.magicAttack,
            data.defense,
            data.magicDefense,
            abilities,
            data.abilityIds);
        ally.SetGrowth(data.growth);
        ally.LoadAbilitiesFromJson();

        ally.gameObject.name = data.name;
        Debug.Log($"[CharacterFactory] {data.name} chargé depuis le JSON : " +
                  $"{data.hp} PV, {data.mp} PM, {abilities.Count} capacité(s).");
    }
}
