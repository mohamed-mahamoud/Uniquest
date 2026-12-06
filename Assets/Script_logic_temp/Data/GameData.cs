using System.Collections.Generic;
using UnityEngine;

public static class GameData
{
    private const string ItemsPath   = "Data/items";
    private const string EnemiesPath = "Data/enemies";
    private const string AbilitiesPath = "Data/abilities";
    private const string CharactersPath = "Data/characters";
    private const string MobSprites  = "Sprites/Mobs/";

    private static Dictionary<string, ItemData> items;
    private static Dictionary<string, EnemyData> enemies;
    private static Dictionary<string, AbilityData> abilities;
    private static Dictionary<string, CharacterData> characters;
    private static readonly Dictionary<string, Sprite> spriteCache = new();

    public static void Load()
    {
        items = new Dictionary<string, ItemData>();
        enemies = new Dictionary<string, EnemyData>();
        abilities = new Dictionary<string, AbilityData>();
        characters = new Dictionary<string, CharacterData>();

        var itemAsset = Resources.Load<TextAsset>(ItemsPath);
        if (itemAsset != null)
            foreach (var i in JsonUtility.FromJson<ItemFile>(itemAsset.text).items)
                items[i.id] = i;
        else
            Debug.LogError($"[GameData] {ItemsPath}.json not found in Resources");

        var enemyAsset = Resources.Load<TextAsset>(EnemiesPath);
        if (enemyAsset != null)
            foreach (var e in JsonUtility.FromJson<EnemyFile>(enemyAsset.text).enemies)
                enemies[e.id] = e;
        else
            Debug.LogError($"[GameData] {EnemiesPath}.json not found in Resources");

        var abilityAsset = Resources.Load<TextAsset>(AbilitiesPath);
        if (abilityAsset != null)
            foreach (var a in JsonUtility.FromJson<AbilityFile>(abilityAsset.text).abilities)
                abilities[a.id] = a;
        else
            Debug.LogWarning($"[GameData] {AbilitiesPath}.json not found in Resources");

        spriteCache.Clear();

        Debug.Log($"[GameData] {items.Count} items, {enemies.Count} enemies, {abilities.Count} abilities loaded");
        var characterAsset = Resources.Load<TextAsset>(CharactersPath);
        if (characterAsset != null)
        {
            CharacterFile file = JsonUtility.FromJson<CharacterFile>(characterAsset.text);
            if (file != null && file.characters != null)
                foreach (CharacterData character in file.characters)
                    if (character != null && !string.IsNullOrWhiteSpace(character.id))
                        characters[character.id] = character;
        }
        else
            Debug.LogError($"[GameData] {CharactersPath}.json not found in Resources");

        Debug.Log($"[GameData] {items.Count} items, {enemies.Count} enemies, " +
                  $"{abilities.Count} abilities, {characters.Count} characters loaded");
    }

    private static void EnsureLoaded()
    {
        if (items == null || enemies == null || abilities == null || characters == null) Load();
    }

    public static ItemData GetItem(string id)
    {
        EnsureLoaded();
        if (items.TryGetValue(id, out var data)) return data;
        Debug.LogError($"[GameData] Unknown item: '{id}'");
        return null;
    }

    public static EnemyData GetEnemy(string id)
    {
        EnsureLoaded();
        if (!string.IsNullOrEmpty(id) && enemies.TryGetValue(id, out var data)) return data;
        Debug.LogError($"[GameData] Unknown enemy: '{id}'");
        return null;
    }

    public static AbilityData GetAbility(string id)
    {
        EnsureLoaded();
        if (abilities.TryGetValue(id, out var data)) return data;
        Debug.LogError($"[GameData] Unknown ability: '{id}'");
        return null;
    }

    public static CharacterData GetCharacter(string id)
    {
        EnsureLoaded();
        if (characters.TryGetValue(id, out CharacterData data)) return data;
        Debug.LogError($"[GameData] Unknown character: '{id}'");
        return null;
    }

    public static IEnumerable<ItemData> AllItems()
    {
        EnsureLoaded();
        return items.Values;
    }

    public static IEnumerable<CharacterData> AllCharacters()
    {
        EnsureLoaded();
        return characters.Values;
    }

    public static List<ItemData> GetShopItems()
    {
        EnsureLoaded();
        var list = new List<ItemData>();
        foreach (var i in items.Values)
            if (i.shopOnly) list.Add(i);
        return list;
    }

    // ---------- Sprites ----------

    public static Sprite GetEnemySprite(string id)
    {
        var data = GetEnemy(id);
        if (data == null || string.IsNullOrEmpty(data.sprite)) return null;

        // "/Assets/mobs/squelette_ennemie.png" -> "squelette_ennemie"
        string name = System.IO.Path.GetFileNameWithoutExtension(data.sprite);
        return LoadSprite(name);
    }

    public static Sprite GetEnemySpriteByName(string spriteName)
    {
        if (string.IsNullOrWhiteSpace(spriteName)) return null;

        string name = System.IO.Path.GetFileNameWithoutExtension(spriteName);
        return LoadSprite(name);
    }

    private static Sprite LoadSprite(string name)
    {
        string lower = name.ToLowerInvariant();
        if (spriteCache.TryGetValue(lower, out var cached) && cached != null) return cached;

        // 1. Chargement direct (casse exacte)
        Sprite sprite = Resources.Load<Sprite>(MobSprites + name);

        // 2. Recherche tolérante : casse différente, ou spritesheet "nom_0"
        if (sprite == null)
        {
            foreach (var s in Resources.LoadAll<Sprite>(MobSprites))
            {
                string n = s.name.ToLowerInvariant();
                if (n == lower || n == lower + "_0")
                {
                    sprite = s;
                    break;
                }
            }
        }

        if (sprite == null)
            Debug.LogWarning($"[GameData] Sprite not found: '{name}' in Resources/{MobSprites}");
        else
            spriteCache[lower] = sprite;   // on ne met jamais un échec en cache

        return sprite;
    }
}