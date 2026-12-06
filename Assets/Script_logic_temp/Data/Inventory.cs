using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[Serializable]
public class Inventory
{
    [SerializeField] private List<Item> items = new List<Item>();
    [SerializeField] public int gold;

    public IReadOnlyList<Item> Items => items;

    // For the inventory UI.
    public event Action OnChanged;

    public void AddGold(int numGold)
    {
        gold += numGold;
        OnChanged?.Invoke();
    }

    public void AddItem(Item item)
    {
        if (item == null) return;

        items.Add(item);
        OnChanged?.Invoke();
    }

    public bool RemoveItem(Item item)
    {
        bool removed = items.Remove(item);
        if (removed) OnChanged?.Invoke();
        return removed;
    }

    public bool HasItem(Item item)
    {
        return item != null && items.Contains(item);
    }

    public void Restore(IEnumerable<Item> restoredItems, int restoredGold)
    {
        items.Clear();
        if (restoredItems != null)
            items.AddRange(restoredItems.Where(item => item != null));

        gold = Math.Max(0, restoredGold);
        OnChanged?.Invoke();
    }

    public int CountOf(Item item)
    {
        return items.Count(i => i == item);
    }

    public List<Item> GetItems()
    {
        return new List<Item>(items);
    }
}