using System;
using UnityEngine;

public static class ItemFactory
{
    public static Item Create(ItemData data)
    {
        if (data == null)
        {
            throw new ArgumentNullException(nameof(data));
        }

        Item item;
        if (string.Equals(data.type, "Weapon", StringComparison.OrdinalIgnoreCase))
            item = ScriptableObject.CreateInstance<Weapon>();
        else if (string.Equals(data.type, "Shield", StringComparison.OrdinalIgnoreCase))
            item = ScriptableObject.CreateInstance<Shield>();
        else if (string.Equals(data.type, "Ring", StringComparison.OrdinalIgnoreCase)
              || string.Equals(data.type, "Anneau", StringComparison.OrdinalIgnoreCase))
            item = ScriptableObject.CreateInstance<Anneau>();
        else if (string.Equals(data.type, "Amulet", StringComparison.OrdinalIgnoreCase))
            item = ScriptableObject.CreateInstance<Amulet>();
        else if (string.Equals(data.type, "Consommable", StringComparison.OrdinalIgnoreCase))
            item = ScriptableObject.CreateInstance<Potion>();
        else
            item = ScriptableObject.CreateInstance<Item>();

        item.Initialize(data);
        if (item is Weapon weapon) weapon.InitializeFromData(data);
        if (item is Shield shield) shield.InitializeFromData(data);
        if (item is Anneau ring) ring.InitializeFromData(data);
        if (item is Amulet amulet) amulet.InitializeFromData(data);
        if (item is Potion potion) potion.InitializeFromData(data);
        item.name = data.name;
        return item;
    }

    public static Item[] CreateAll(TextAsset json)
    {
        if (json == null)
        {
            throw new ArgumentNullException(nameof(json));
        }

        ItemFile file = JsonUtility.FromJson<ItemFile>(json.text);
        if (file == null || file.items == null)
        {
            throw new InvalidOperationException("Le fichier JSON des objets ne contient pas de liste 'items'.");
        }

        Item[] items = new Item[file.items.Count];
        for (int i = 0; i < file.items.Count; i++)
        {
            items[i] = Create(file.items[i]);
        }

        return items;
    }

    public static Item CreateByName(TextAsset json, string itemName)
    {
        if (json == null)
        {
            throw new ArgumentNullException(nameof(json));
        }

        ItemFile file = JsonUtility.FromJson<ItemFile>(json.text);
        if (file == null || file.items == null)
        {
            throw new InvalidOperationException("Le fichier JSON des objets ne contient pas de liste 'items'.");
        }

        Item item = new Item();
        for (int i = 0; i < file.items.Count; i++)
        {
            if (file.items[i].name == itemName)
                item = Create(file.items[i]);
        }

        return item;
    }
}
