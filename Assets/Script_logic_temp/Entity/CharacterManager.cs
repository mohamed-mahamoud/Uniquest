using System;
using System.Collections.Generic;
using UnityEngine;

public class CharacterManager : MonoBehaviour
{
    public static CharacterManager Instance { get; private set; }

    [SerializeField] private List<Allies> availableCharacters = new List<Allies>();
    [SerializeField] private List<Allies> selectedCharacters = new List<Allies>();
    [SerializeField] private int maxSelected = 2;
    [Header("JSON startup")]
    [SerializeField] private bool loadHeroFromJson = true;
    [SerializeField] private string startingHeroId = "hero";
    [SerializeField] private string startingSecondCharacterId = "brun";
    [SerializeField] private string startingActiveCharacterId = "hero";
    [SerializeField] private Inventory sharedInventory = new Inventory();
    [SerializeField, Min(0)] private int gold;

    public IReadOnlyList<Allies> AvailableCharacters => availableCharacters;
    public IReadOnlyList<Allies> SelectedCharacters => selectedCharacters;
    public Allies ActiveCharacter => selectedCharacters.Count > 0 ? selectedCharacters[0] : null;
    public Inventory SharedInventory => sharedInventory;
    public int MaxSelected => maxSelected;
    public int Gold => gold;

    // For the team-selection UI
    public event Action OnRosterChanged;
    public event Action OnSelectionChanged;
    public event Action<int> OnGoldChanged;

    public void AddGold(int amount)
    {
        if (amount <= 0) return;

        gold += amount;
        OnGoldChanged?.Invoke(gold);
    }

    public bool SpendGold(int amount)
    {
        if (amount < 0 || gold < amount) return false;

        gold -= amount;
        OnGoldChanged?.Invoke(gold);
        return true;
    }

    public void SetGold(int amount)
    {
        gold = Mathf.Max(0, amount);
        OnGoldChanged?.Invoke(gold);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        GameData.Load();

        if (loadHeroFromJson)
            LoadStartingHero();

        // Clean up what was set in the Inspector.
        PruneDestroyedCharacters();
        while (selectedCharacters.Count > maxSelected)
            selectedCharacters.RemoveAt(selectedCharacters.Count - 1);

        if (loadHeroFromJson)
        {
            LoadStartingSecondCharacter();
            SetStartingActiveCharacter();
            RecruitCharactersForLevel(GetHighestAvailableLevel());
        }

        foreach (Allies hero in availableCharacters)
            if (hero != null && hero.Abilities.Count == 0)
                hero.LoadAbilitiesFromJson();
    }

    private void LoadStartingHero()
    {
        Allies hero = RecruitCharacter(startingHeroId);
        if (hero == null)
            return;

        // A scene may still contain an old empty placeholder in the selected list.
        selectedCharacters.RemoveAll(selected =>
            selected == null ||
            (selected != hero &&
             string.IsNullOrEmpty(selected.CharacterId) &&
             string.IsNullOrEmpty(selected.Name)));

        if (!selectedCharacters.Contains(hero))
        {
            while (selectedCharacters.Count >= maxSelected)
                selectedCharacters.RemoveAt(selectedCharacters.Count - 1);

            selectedCharacters.Add(hero);
            OnSelectionChanged?.Invoke();
        }

        GiveStartingGear(hero);
    }

    private void LoadStartingSecondCharacter()
    {
        if (string.IsNullOrWhiteSpace(startingSecondCharacterId))
            return;

        Allies character = RecruitCharacter(startingSecondCharacterId);
        if (character == null)
            return;

        if (!selectedCharacters.Contains(character) && !SelectCharacter(character))
            Debug.LogWarning($"[CharacterManager] Could not add '{character.Name}' to the starting team.");
    }

    private void SetStartingActiveCharacter()
    {
        if (string.IsNullOrWhiteSpace(startingActiveCharacterId))
            return;

        Allies character = selectedCharacters.Find(candidate =>
            candidate != null && candidate.CharacterId == startingActiveCharacterId);
        if (character == null)
        {
            Debug.LogWarning(
                $"[CharacterManager] Starting active character '{startingActiveCharacterId}' is not selected.");
            return;
        }

        SetActiveCharacter(character);
    }

    private void GiveStartingGear(Allies hero)
    {
        foreach (ItemData data in GameData.AllItems())
        {
            if (data == null || !data.startingGear)
                continue;

            Item item = ItemFactory.Create(data);
            sharedInventory.AddItem(item);

            bool equipped = false;
            if (item is Weapon weapon)
                equipped = EquipWeapon(hero, weapon);
            else if (item is Shield shield)
                equipped = EquipShield(hero, shield);
            else if (item is Anneau ring)
                equipped = EquipRing(hero, ring);
            else if (item is Amulet amulet)
                equipped = EquipAmulet(hero, amulet);

            Debug.Log($"[CharacterManager] Starting item '{item.ItemName}' " +
                      $"{(equipped ? "equipped" : "added to inventory")} for '{hero.Name}'.");
        }
    }

    public Allies RecruitCharacter(string characterId)
    {
        PruneDestroyedCharacters();

        CharacterData data = GameData.GetCharacter(characterId);
        if (data == null)
            return null;

        Allies existing = availableCharacters.Find(character =>
            character != null &&
            (character.CharacterId == data.id || character.Name == data.name));
        if (existing != null)
        {
            if (existing.Abilities.Count == 0)
                CharacterFactory.Configure(existing, data);
            return existing;
        }

        // Reuse an old scene placeholder instead of adding a second hero.
        Allies placeholder = availableCharacters.Find(character =>
            character != null &&
            character.GetComponent<RectTransform>() == null &&
            string.IsNullOrEmpty(character.CharacterId) &&
            string.IsNullOrEmpty(character.Name));
        if (placeholder != null)
        {
            CharacterFactory.Configure(placeholder, data);
            return placeholder;
        }

        Allies character = CharacterFactory.Create(data.id, transform);
        if (character == null)
            return null;

        availableCharacters.Add(character);
        OnRosterChanged?.Invoke();
        return character;
    }

    public void RecruitCharactersForLevel(int level)
    {
        foreach (CharacterData data in GameData.AllCharacters())
        {
            if (data == null || data.joinLevel > level)
                continue;

            RecruitCharacter(data.id);
        }
    }

    private int GetHighestAvailableLevel()
    {
        int highestLevel = 1;
        foreach (Allies character in availableCharacters)
            if (character != null)
                highestLevel = Mathf.Max(highestLevel, character.Level);

        return highestLevel;
    }

    //Team

    public bool AddCharacter(Allies character)
    {
        if (character == null || availableCharacters.Contains(character)) return false;

        availableCharacters.Add(character);
        OnRosterChanged?.Invoke();
        return true;
    }

    public bool RemoveCharacter(Allies character)
    {
        if (!availableCharacters.Remove(character)) return false;

        bool wasSelected = selectedCharacters.Remove(character);

        OnRosterChanged?.Invoke();
        if (wasSelected) OnSelectionChanged?.Invoke();
        return true;
    }

    // first personn selection

    public bool SelectCharacter(Allies character)
    {
        if (character == null || !availableCharacters.Contains(character)) return false;
        if (selectedCharacters.Contains(character)) return false;
        if (selectedCharacters.Count >= maxSelected) return false;

        selectedCharacters.Add(character);
        OnSelectionChanged?.Invoke();
        return true;
    }

    public bool SwitchActiveCharacter(Allies character)
    {
        PruneDestroyedCharacters();

        if (character == null || !availableCharacters.Contains(character)) return false;
        if (selectedCharacters.Count == 1 && selectedCharacters[0] == character) return true;

        selectedCharacters.Clear();
        selectedCharacters.Add(character);
        OnSelectionChanged?.Invoke();
        return true;
    }

    public bool SetActiveCharacter(Allies character)
    {
        PruneDestroyedCharacters();

        if (character == null)
            return false;

        int selectedIndex = selectedCharacters.IndexOf(character);
        if (selectedIndex < 0)
            return false;
        if (selectedIndex == 0)
            return true;

        selectedCharacters.RemoveAt(selectedIndex);
        selectedCharacters.Insert(0, character);
        OnSelectionChanged?.Invoke();
        return true;
    }

    public bool UnselectCharacter(Allies character)
    {
        if (!selectedCharacters.Remove(character)) return false;

        OnSelectionChanged?.Invoke();
        return true;
    }

    // A copy, so nobody can change the selection by accident.
    public IReadOnlyList<Allies> GetSelectedCharacters()
    {
        PruneDestroyedCharacters();
        return new List<Allies>(selectedCharacters);
    }

    private void PruneDestroyedCharacters()
    {
        int removedAvailable = availableCharacters.RemoveAll(character => character == null);
        int removedSelected = selectedCharacters.RemoveAll(character =>
            character == null || !availableCharacters.Contains(character));

        if (removedAvailable == 0 && removedSelected == 0)
            return;

        Debug.LogWarning("[CharacterManager] Removed characters destroyed during a scene change.");
        OnRosterChanged?.Invoke();
        if (removedSelected > 0)
            OnSelectionChanged?.Invoke();
    }


    // Equips a weapon from the inventory and puts the previous one back.
   public bool EquipWeapon(Allies hero, Weapon weapon)
    {
      if (hero == null || weapon == null || !sharedInventory.HasItem(weapon)) return false;

        Weapon previous = hero.EquipWeapon(weapon);
        sharedInventory.RemoveItem(weapon);

        if (previous != null)
            sharedInventory.AddItem(previous);

        return true;
    }

    public bool EquipShield(Allies hero, Shield shield)
    {
        if (hero == null || shield == null || !sharedInventory.HasItem(shield)) return false;

        Shield previous = hero.EquipShield(shield);
        sharedInventory.RemoveItem(shield);
        if (previous != null) sharedInventory.AddItem(previous);
        return true;
    }

    public bool EquipRing(Allies hero, Anneau ring)
    {
        if (hero == null || ring == null || !sharedInventory.HasItem(ring)) return false;

        Anneau previous = hero.EquipRing(ring);
        sharedInventory.RemoveItem(ring);
        if (previous != null) sharedInventory.AddItem(previous);
        return true;
    }

    public bool EquipAmulet(Allies hero, Amulet amulet)
    {
        if (hero == null || amulet == null || !sharedInventory.HasItem(amulet)) return false;

        Amulet previous = hero.EquipAmulet(amulet);
        sharedInventory.RemoveItem(amulet);
        if (previous != null) sharedInventory.AddItem(previous);
        return true;
    }

    public void RestAll()
    {
        foreach (Allies hero in availableCharacters)
            hero.RestoreFull();
    }
}