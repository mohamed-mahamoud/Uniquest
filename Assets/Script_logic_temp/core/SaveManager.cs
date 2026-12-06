using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class SaveManager : MonoBehaviour
{
    [SerializeField] private Transform playerOnMap;                    
    [SerializeField] private List<Allies> party = new List<Allies>();  // allies in the party, to save their state

    [Header("Debug (visible in Inspector)")]
    [SerializeField] public int currentDropSeed;
    [SerializeField] private float playTimeSeconds;

    private const string DateFormat = "dd/MM/yyyy HH:mm:ss";

    private void Start()
    {
        if (SaveSystem.Pending != null)
        {
            // Loading a save: restore its seed
            Apply(SaveSystem.Pending);
            SaveSystem.ClearPending();
            Debug.Log($"[Seed] Loaded save, DropSeed = {GameSeed.DropSeed}");
        }
        else
        {
            // New game: seed already created by MainMenuManager.Play().
            if (GameSeed.DropSeed == 0)
                GameSeed.NewGame();

            Debug.Log($"[Seed] New game, DropSeed = {GameSeed.DropSeed}");
        }

        currentDropSeed = GameSeed.DropSeed;
    }

    private void Update()
    {
        playTimeSeconds += Time.unscaledDeltaTime;

        // TEMP test key: F5 = automatic save
        if (Keyboard.current != null && Keyboard.current.f5Key.wasPressedThisFrame)
            SaveAuto();
    }

    // Each call writes in the next slot: first empty one, otherwise the oldest
    public void SaveAuto()
    {
        SaveNow(FindTargetSlot());
    }

    // Saves in a specific slot: 0, 1 or 2
    public void SaveNow(int slot)
    {
        if (playerOnMap == null)
        {
            Debug.LogError("[Save] Player On Map is not assigned.");
            return;
        }

        var data = new SaveData
        {
            sceneName = SceneManager.GetActiveScene().name,
            posX = playerOnMap.position.x,
            posY = playerOnMap.position.y,
            dropSeed = GameSeed.DropSeed,
        };

        foreach (Allies hero in party)
            data.heroes.Add(hero.ExportSave());

        Inventory inventory = InventoryHolder.GetActiveInventory();
        if (inventory != null)
        {
            data.gold = inventory.gold;
            foreach (Item item in inventory.Items)
                if (item != null && !string.IsNullOrWhiteSpace(item.Id))
                    data.items.Add(item.Id);
        }
        else
        {
            Debug.LogWarning("[Save] No active inventory found; items and gold were not saved.");
        }

        if (SaveSystem.Save(data, slot))
        {
            SaveSlotSelection.Select(slot);
            Debug.Log($"[Save] Slot {slot + 1} saved ({data.saveDate}), seed = {data.dropSeed}");
        }
        else
        {
            Debug.LogError($"[Save] Slot {slot + 1} failed.");
        }
    }

    // First empty slot, otherwise the oldest one
    private int FindTargetSlot()
    {
        for (int i = 0; i < SaveSystem.SlotCount; i++)
            if (!SaveSystem.Exists(i)) return i;

        int oldest = 0;
        DateTime oldestDate = DateTime.MaxValue;

        for (int i = 0; i < SaveSystem.SlotCount; i++)
        {
            SaveData data = SaveSystem.Read(i);
            if (data == null) continue;

            if (DateTime.TryParseExact(data.saveDate, DateFormat, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out DateTime date) && date < oldestDate)
            {
                oldestDate = date;
                oldest = i;
            }
        }

        return oldest;
    }

    private void Apply(SaveData data)
    {
        GameSeed.Load(data.dropSeed);
        playTimeSeconds = data.playTimeSeconds;

        playerOnMap.position = new Vector3(data.posX, data.posY, playerOnMap.position.z);

        foreach (HeroSave save in data.heroes)
        {
            Allies hero = party.Find(h => h.Name == save.heroName);
            if (hero == null)
            {
                Debug.LogWarning($"Hero not found: {save.heroName}");
                continue;
            }
            hero.ImportSave(save);
        }

        Inventory inventory = InventoryHolder.GetActiveInventory();
        if (inventory == null)
        {
            Debug.LogError("[Save] No active inventory found; saved items and gold were not restored.");
            return;
        }

        List<Item> restoredItems = new List<Item>();
        if (data.items != null)
        {
            foreach (string itemId in data.items)
            {
                if (string.IsNullOrWhiteSpace(itemId))
                    continue;

                ItemData itemData = GameData.GetItem(itemId);
                if (itemData != null)
                    restoredItems.Add(ItemFactory.Create(itemData));
            }
        }

        inventory.Restore(restoredItems, data.gold);
    }
}