using System;
using UnityEngine;

public static class EnemyFactory
{
    public static Enemies CreateCombatEnemy(string id, Transform parent = null)
    {
        EnemyData data = GameData.GetEnemy(id);
        if (data == null) return null;

        GameObject enemyObject = new GameObject(data.name);
        if (parent != null)
            enemyObject.transform.SetParent(parent);

        Enemies enemy = enemyObject.AddComponent<Enemies>();
        var abilities = new System.Collections.Generic.List<Ability>();
        if (data.abilityIds != null)
        {
            foreach (string abilityId in data.abilityIds)
            {
                if (string.IsNullOrWhiteSpace(abilityId))
                    continue;

                Ability ability = AbilityFactory.Create(abilityId);
                if (ability != null) abilities.Add(ability);
            }
        }

        var bossPhases = new System.Collections.Generic.List<BossPhase>();
        if (data.isBoss && data.bossPhases != null)
        {
            foreach (BossPhaseData phaseData in data.bossPhases)
            {
                if (phaseData == null) continue;

                var phaseAbilities = new System.Collections.Generic.List<Ability>();
                if (phaseData.abilityIds != null)
                {
                    foreach (string abilityId in phaseData.abilityIds)
                    {
                        if (string.IsNullOrWhiteSpace(abilityId))
                            continue;

                        Ability ability = AbilityFactory.Create(abilityId);
                        if (ability != null) phaseAbilities.Add(ability);
                    }
                }

                bossPhases.Add(new BossPhase(
                    phaseData.triggerHealthPercent,
                    phaseData.healthPercentOnEnter,
                    phaseData.phaseName,
                    phaseData.sprite,
                    phaseData.ailevel,
                    phaseAbilities));
            }
        }

        enemy.Initialize(
            data.name,
            1,
            data.hp,
            data.speed,
            data.attack,
            0,
            data.defense,
            0,
            abilities,
            data.goldMin,
            data.goldMax,
            data.droprolls,
            data.nothingChance,
            data.drops,
            data.ailevel,
            data.isBoss,
            bossPhases,
            data.levelOffset);

        Debug.Log($"[EnemyFactory] {data.name} chargé depuis le JSON : " +
                  $"{data.hp} PV, {data.attack} attaque, {data.defense} défense, {data.speed} vitesse, " +
                  $"{abilities.Count} ability(s).");
        return enemy;
    }

    public static EnemyTemplate Create(EnemyData data)
    {
        if (data == null)
        {
            throw new ArgumentNullException(nameof(data));
        }

        EnemyTemplate enemy = ScriptableObject.CreateInstance<EnemyTemplate>();
        enemy.Initialize(data);
        enemy.name = data.name;
        return enemy;
    }

    public static EnemyTemplate[] CreateAll(TextAsset json)
    {
        if (json == null)
        {
            throw new ArgumentNullException(nameof(json));
        }

        EnemyFile file = JsonUtility.FromJson<EnemyFile>(json.text);
        if (file == null || file.enemies == null)
        {
            throw new InvalidOperationException("Le fichier JSON des ennemis ne contient pas de liste 'enemies'.");
        }

        EnemyTemplate[] enemies = new EnemyTemplate[file.enemies.Count];
        for (int i = 0; i < file.enemies.Count; i++)
        {
            enemies[i] = Create(file.enemies[i]);
        }

        return enemies;
    }
}
