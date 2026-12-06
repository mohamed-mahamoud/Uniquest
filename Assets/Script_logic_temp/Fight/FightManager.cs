using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class FightManager : MonoBehaviour
{
    [Header("Limits")]
    [SerializeField] private int maxHeroes = 2;
    [SerializeField] private int maxEnemies = 4;

    [Header("Player actions")]
    [SerializeField] private bool allowFlee = true;
    [Tooltip("Defend: bonus (in %) to both defenses until the hero's next turn.")]
    [SerializeField, Range(10, 200)] private int defendBonusPercent = 50;
    [Tooltip("Flee: base chance of success, raised or lowered by the speed difference.")]
    [SerializeField, Range(0f, 1f)] private float baseFleeChance = 0.5f;

    [Header("Timing (seconds)")]
    [SerializeField] private float startDelay = 0.5f;
    [SerializeField] private float turnDelay = 0.5f;

    private enum PlayerActionKind { None, UseAbility, UseItem, Defend, Flee }

    private readonly List<Allies> heroes = new List<Allies>();
    private readonly List<Enemies> enemies = new List<Enemies>();
    private readonly Queue<Entity> turnQueue = new Queue<Entity>();

    // Player input
    private PlayerActionKind actionKind = PlayerActionKind.None;
    private Ability chosenAbility;   // null = basic attack
    private Item chosenItem;
    private Entity chosenTarget;
    private bool fled;

    // Read-only state for the UI and the map
    public FightState State { get; private set; } = FightState.Start;
    public bool IsFighting { get; private set; }         // block walking and encounters while true
    public bool CanFlee => allowFlee;
    public Entity CurrentEntity { get; private set; }    // whose turn it is
    public Allies ActiveHero { get; private set; }
    public IReadOnlyList<Allies> HeroTeam => heroes;
    public IReadOnlyList<Enemies> EnemyTeam => enemies;
    public int LastGoldReward { get; private set; }
    public int LastExperienceReward { get; private set; }
    public IReadOnlyList<Item> LastDroppedItems => lastDroppedItems;

    private readonly List<Item> lastDroppedItems = new List<Item>();

    // Events
    public event Action<Entity> OnTurnStarted;
    public event Action<Entity> OnTurnSkipped;
    public event Action<Entity, Ability, IReadOnlyList<Entity>> OnActionPerformed;
    public event Action<Entity, Item, Entity> OnItemUsed;
    public event Action<Item> OnItemDropped;
    public event Action<Entity> OnDefended;
    public event Action<Entity> OnFleeFailed;
    public event Action<Entity, Entity> OnGuarded;   // guardian, entity it protected

    public event Action<FightState> OnStateChanged;
    public event Action<FightState> OnFightEnded;
    public event Action<Allies, Allies> OnActiveHeroChanged;

    // Inventory

    // The persistent player inventory (same one as chests and the UI), with a fallback
    private static Inventory GetInventory()
    {
        return InventoryHolder.GetActiveInventory();
    }

    // Starting a fight

    public bool StartFight(IReadOnlyList<Allies> selectedHeroes, IReadOnlyList<Enemies> opponents)
    {
        if (IsFighting) return false;

        ClearFightState();
        LastGoldReward = 0;
        LastExperienceReward = 0;
        lastDroppedItems.Clear();
        heroes.Clear();
        heroes.AddRange(selectedHeroes.Where(h => h != null).Take(maxHeroes));

        enemies.AddRange(opponents.Where(e => e != null).Take(maxEnemies));

        if (enemies.Count == 0)
        {
            Debug.LogWarning("FightManager: no enemy to fight.");
            ClearFightState();
            return false;
        }

        if (heroes.Count == 0 || heroes.All(h => h.IsDefeated()))
        {
            Debug.LogWarning("FightManager: no hero able to fight.");
            ClearFightState();
            return false;
        }

        ActiveHero = heroes.First(hero => !hero.IsDefeated());
        OnActiveHeroChanged?.Invoke(null, ActiveHero);

        int averagePartyLevel = Mathf.Max(
            1,
            Mathf.FloorToInt(heroes.Average(hero => (float)hero.Level) + 0.5f));
        foreach (Enemies enemy in enemies)
            enemy.SetEncounterLevel(averagePartyLevel + enemy.LevelOffset);

        fled = false;
        actionKind = PlayerActionKind.None;

        IsFighting = true;
        StartCoroutine(FightLoop());
        return true;
    }

    // Ability (null = basic attack) on a target. Self and area abilities ignore the target.
    public bool SubmitPlayerAction(Ability ability, Entity target)
    {
        if (!CanAcceptAction()) return false;
        if (!IsValidChoice(CurrentEntity, ability, target)) return false;

        chosenAbility = ability;
        chosenTarget = target;
        actionKind = PlayerActionKind.UseAbility;
        return true;
    }

    // Item (a potion...) on an ally.
    public bool SubmitItemAction(Item item, Entity target)
    {
        if (!CanAcceptAction()) return false;
        if (!IsValidItemChoice(CurrentEntity, item, target)) return false;

        chosenItem = item;
        chosenTarget = target;
        actionKind = PlayerActionKind.UseItem;
        return true;
    }

    // The hero defends: more defense until its next turn.
    public bool SubmitDefend()
    {
        if (!CanAcceptAction()) return false;

        actionKind = PlayerActionKind.Defend;
        return true;
    }

    // The hero tries to run away (the turn is lost if it fails).
    public bool SubmitFlee()
    {
        if (!CanAcceptAction() || !allowFlee) return false;

        actionKind = PlayerActionKind.Flee;
        return true;
    }

    private bool CanAcceptAction()
    {
        return State == FightState.PlayerTurn && actionKind == PlayerActionKind.None;
    }

    // Main loop

    private IEnumerator FightLoop()
    {
        SetState(FightState.Start);
        yield return new WaitForSeconds(startDelay);

        while (true)
        {
            BuildTurnQueue();

            while (turnQueue.Count > 0)
            {
                Entity current = turnQueue.Dequeue();
                if (current == null) continue;
                if (current.IsDefeated())
                {
                    if (current == ActiveHero)
                    {
                        if (CheckFightEnd()) yield break;
                        SwitchActiveHeroIfDefeated();
                    }
                    continue;
                }

                CurrentEntity = current;
                OnTurnStarted?.Invoke(current);

                // Start of turn: poison, bleed, burn... buffs wear off, cooldowns count down.
                current.ProcessTurnEffects();
                if (current is Allies manaAlly)
                    manaAlly.RegenerateMana();

                if (current.IsDefeated())
                {
                    if (CheckFightEnd()) yield break;
                    SwitchActiveHeroIfDefeated();
                    continue;
                }

                // Stunned: loses the turn.
                if (current.ConsumeSkipTurn())
                {
                    OnTurnSkipped?.Invoke(current);
                    yield return new WaitForSeconds(turnDelay);
                    continue;
                }

                if (current is Allies ally)
                {
                    SetState(FightState.PlayerTurn);
                    yield return PlayerTurn(ally);

                    if (fled)
                    {
                        EndFight(FightState.Fled);
                        yield break;
                    }
                }
                else if (current is Enemies enemy)
                {
                    SetState(FightState.EnemyTurn);
                    yield return EnemyTurn(enemy);
                }

                if (CheckFightEnd()) yield break;
                SwitchActiveHeroIfDefeated();
            }
        }
    }

    // The active hero and all enemies act, fastest first.
    private void BuildTurnQueue()
    {
        turnQueue.Clear();

        List<Entity> combatants = new List<Entity>();
        if (ActiveHero != null && !ActiveHero.IsDefeated())
            combatants.Add(ActiveHero);
        combatants.AddRange(enemies);

        IEnumerable<Entity> order = combatants
            .Where(e => !e.IsDefeated())
            .OrderByDescending(e => e.Speed);

        foreach (Entity e in order)
            turnQueue.Enqueue(e);
    }

    // Turns

    private IEnumerator PlayerTurn(Allies hero)
    {
        actionKind = PlayerActionKind.None;
        chosenAbility = null;
        chosenItem = null;
        chosenTarget = null;

        // Wait for the player (no Update needed).
        yield return new WaitUntil(() => actionKind != PlayerActionKind.None);

        switch (actionKind)
        {
            case PlayerActionKind.UseAbility:
                ResolveAction(hero, chosenAbility, chosenTarget);
                break;
            case PlayerActionKind.UseItem:
                UseItem(hero, chosenItem, chosenTarget);
                break;
            case PlayerActionKind.Defend:
                Defend(hero);
                break;
            case PlayerActionKind.Flee:
                TryFlee(hero);
                break;
        }

        yield return new WaitForSeconds(turnDelay);
    }

    private IEnumerator EnemyTurn(Enemies enemy)
    {
        yield return new WaitForSeconds(turnDelay);   // "thinking" pause

        BattleAction action = enemy.ChooseAction(GetOpponents(enemy), GetTeam(enemy));
        ResolveAction(enemy, action.Ability, action.Target);

        yield return new WaitForSeconds(turnDelay);
    }

    // Actions

    private void ResolveAction(Entity user, Ability ability, Entity chosen)
    {
        // Not enough mana: falls back to a basic attack
        if (ability != null && user is Allies ally && !ally.CanSpendMana(ability.ManaCost))
        {
            ability = null;
        }

        TargetType type = ability != null ? ability.TargetType : TargetType.SingleEnemy;
        List<Entity> targets = ResolveTargets(user, type, chosen);

        if (targets.Count == 0) return;

        if (ability != null && user is Allies manaUser && !manaUser.SpendMana(ability.ManaCost))
            return;

        foreach (Entity target in targets)
        {
            if (ability != null)
                ability.Use(user, target);
            else
                user.Attack(target);
        }

        if (ability != null)
            ability.ApplyRecoil(user);

        user.StartCooldown(ability);
        OnActionPerformed?.Invoke(user, ability, targets);
    }

    private void UseItem(Entity user, Item item, Entity target)
    {
        if (!IsValidItemChoice(user, item, target))
            return;

        bool consumed = item.Use(target);

        // The used item is removed from the persistent inventory
        if (consumed)
        {
            Inventory inventory = GetInventory();
            if (inventory != null)
                inventory.RemoveItem(item);
        }

        OnItemUsed?.Invoke(user, item, target);
    }

    private void Defend(Entity user)
    {
        int physicalBonus = Mathf.Max(1, user.PhysicalDefense * defendBonusPercent / 100);
        int magicalBonus = Mathf.Max(1, user.MagicalDefense * defendBonusPercent / 100);

        // Lasts 1 turn: wears off at the start of the hero's next turn.
        user.ApplyModifier(new StatModifier(StatType.PhysicalDefense, physicalBonus, 1, false));
        user.ApplyModifier(new StatModifier(StatType.MagicalDefense, magicalBonus, 1, false));

        OnDefended?.Invoke(user);
    }

    // Chance = base chance + 2% per point of speed advantage (heroes vs enemies), between 10% and 90%.
    private void TryFlee(Entity user)
    {
        float heroSpeed = (float)heroes.Where(h => !h.IsDefeated()).Average(h => h.Speed);
        float enemySpeed = (float)enemies.Where(e => !e.IsDefeated()).Average(e => e.Speed);

        float chance = Mathf.Clamp(baseFleeChance + (heroSpeed - enemySpeed) * 0.02f, 0.1f, 0.9f);

        if (UnityEngine.Random.value < chance)
            fled = true;
        else
            OnFleeFailed?.Invoke(user);
    }

    private List<Entity> ResolveTargets(Entity user, TargetType type, Entity chosen)
    {
        List<Entity> targets;

        switch (type)
        {
            case TargetType.Self:
                targets = new List<Entity> { user };
                break;
            case TargetType.AllEnemies:
                targets = GetOpponents(user);
                break;
            case TargetType.AllAllies:
                targets = GetTeam(user);
                break;
            case TargetType.SingleEnemy:
                // A guarding teammate takes the hit instead of the chosen target.
                targets = new List<Entity> { RedirectToGuardian(chosen) };
                break;
            default: // SingleAlly / FallenAlly
                targets = new List<Entity> { chosen };
                break;
        }

        // Only FallenAlly aims at defeated entities (revive).
        bool wantsFallen = type == TargetType.FallenAlly;
        return targets.Where(t => t != null && t.IsDefeated() == wantsFallen).ToList();
    }

    // If a teammate of the target is guarding, it takes the hit.
    private Entity RedirectToGuardian(Entity target)
    {
        if (target == null) return null;

        Entity guardian = GetTeam(target).FirstOrDefault(e => e != target && e.IsGuarding);
        if (guardian == null) return target;

        OnGuarded?.Invoke(guardian, target);
        return guardian;
    }

    // Validation of the player's choices

    private bool IsValidChoice(Entity user, Ability ability, Entity target)
    {
        if (user == null) return false;

        if (ability != null)
        {
            if (!user.Abilities.Contains(ability)) return false;
            if (ability.LevelRequired > user.Level) return false;
            if (user.IsOnCooldown(ability)) return false;
            if (user is Allies ally && !ally.CanSpendMana(ability.ManaCost)) return false;
        }

        TargetType type = ability != null ? ability.TargetType : TargetType.SingleEnemy;

        switch (type)
        {
            case TargetType.SingleEnemy:
                return target != null && !target.IsDefeated() && GetOpponents(user).Contains(target);
            case TargetType.SingleAlly:
                return target != null && !target.IsDefeated() && GetTeam(user).Contains(target);
            case TargetType.FallenAlly:
                return target != null && target.IsDefeated() && GetTeam(user).Contains(target);
            default:
                return true; // Self, AllEnemies, AllAllies: no target to pick
        }
    }

    private bool IsValidItemChoice(Entity user, Item item, Entity target)
    {
        if (user == null || item == null)
            return false;

        Inventory inventory = GetInventory();
        if (inventory == null)
            return false;

        return item.UsableInFight &&
               inventory.HasItem(item) &&
               target != null &&
               GetTeam(user).Contains(target) &&
               item.CanUse(target);
    }

    // Teams

    // The entity's own side (itself included).
    private List<Entity> GetTeam(Entity entity)
    {
        return entity is Allies
            ? ActiveHero != null && !ActiveHero.IsDefeated()
                ? new List<Entity> { ActiveHero }
                : new List<Entity>()
            : enemies.Cast<Entity>().ToList();
    }

    private List<Entity> GetOpponents(Entity entity)
    {
        return entity is Allies
            ? enemies.Cast<Entity>().ToList()
            : ActiveHero != null && !ActiveHero.IsDefeated()
                ? new List<Entity> { ActiveHero }
                : new List<Entity>();
    }

    private void SwitchActiveHeroIfDefeated()
    {
        if (ActiveHero == null || !ActiveHero.IsDefeated())
            return;

        Allies previousHero = ActiveHero;
        int previousIndex = heroes.IndexOf(previousHero);
        for (int offset = 1; offset <= heroes.Count; offset++)
        {
            Allies nextHero = heroes[(previousIndex + offset) % heroes.Count];
            if (nextHero == null || nextHero.IsDefeated())
                continue;

            ActiveHero = nextHero;
            CurrentEntity = null;
            SetState(FightState.Start);
            OnActiveHeroChanged?.Invoke(previousHero, nextHero);
            return;
        }
    }

    // End of fight

    private bool CheckFightEnd()
    {
        if (enemies.All(e => e.IsDefeated()))
        {
            EndFight(FightState.Won);
            return true;
        }

        if (heroes.All(h => h.IsDefeated()))
        {
            EndFight(FightState.Lost);
            return true;
        }

        return false;
    }

    private void EndFight(FightState result)
    {
        SetState(result);

        // Buffs, DoTs and cooldowns must not carry over to the next fight.
        foreach (Allies hero in heroes)
        {
            hero.ClearEffects();
            hero.RestoreMana();
        }
        foreach (Enemies enemy in enemies)
            enemy.ClearEffects();

        if (result == FightState.Won)
        {
            int xp = enemies.Sum(e => e.ExperienceReward);
            LastExperienceReward = xp;
            Debug.Log($"[Loot] Victory! Total XP gained: {xp}.");

            CharacterManager characterManager = CharacterManager.Instance;
            IEnumerable<Allies> recipients = characterManager != null
                ? characterManager.AvailableCharacters
                : heroes;
            HashSet<Allies> rewardedCharacters = new HashSet<Allies>();
            GrantExperience(recipients, xp, rewardedCharacters);

            if (characterManager != null)
            {
                while (true)
                {
                    int partyLevel = characterManager.AvailableCharacters
                        .Where(hero => hero != null)
                        .Select(hero => hero.Level)
                        .DefaultIfEmpty(1)
                        .Max();
                    characterManager.RecruitCharactersForLevel(partyLevel);

                    Allies[] newCharacters = characterManager.AvailableCharacters
                        .Where(hero => hero != null && !rewardedCharacters.Contains(hero))
                        .ToArray();
                    if (newCharacters.Length == 0)
                        break;

                    GrantExperience(newCharacters, xp, rewardedCharacters);
                }
            }

            // Gold and drops go to the persistent inventory (same one as chests and the UI)
            Inventory inventory = GetInventory();
            if (inventory == null)
            {
                Debug.LogWarning("[Loot] No inventory found, gold and drops are lost.");
            }
            else
            {
                foreach (Enemies enemy in enemies)
                {
                    if (enemy.GoldMax >= enemy.GoldMin)
                    {
                        int gold = UnityEngine.Random.Range(enemy.GoldMin, enemy.GoldMax + 1);
                        inventory.AddGold(gold);
                        LastGoldReward += gold;
                        Debug.Log($"[Loot] {enemy.Name}: +{gold} gold (total: {inventory.gold}).");
                    }

                    GrantDrops(enemy, inventory);
                }
            }
        }

        IsFighting = false;

        OnFightEnded?.Invoke(result);

        if (!IsFighting)
            ClearFightState();
    }

    private static void GrantExperience(
        IEnumerable<Allies> recipients,
        int amount,
        HashSet<Allies> rewardedCharacters)
    {
        foreach (Allies hero in recipients.Where(hero => hero != null).Distinct())
        {
            if (!rewardedCharacters.Add(hero))
                continue;
            if (amount <= 0)
                continue;

            hero.GainExperience(amount);
            Debug.Log($"[Loot] {hero.Name}: +{amount} XP.");
        }
    }

    private void GrantDrops(Enemies enemy, Inventory inventory)
    {
        if (enemy == null || inventory == null) return;

        if (enemy.DropRolls <= 0 || enemy.Drops.Count == 0)
        {
            Debug.Log($"[Loot] {enemy.Name}: no drop configured.");
            return;
        }

        for (int roll = 0; roll < enemy.DropRolls; roll++)
        {
            if (UnityEngine.Random.value < enemy.NothingChance)
            {
                Debug.Log($"[Loot] {enemy.Name}: roll {roll + 1}, nothing.");
                continue;
            }

            int totalWeight = enemy.Drops
                .Where(drop => drop != null && drop.weight > 0)
                .Sum(drop => drop.weight);
            if (totalWeight <= 0)
            {
                Debug.LogWarning($"[Loot] {enemy.Name}: invalid drop weights.");
                continue;
            }

            int pickedWeight = UnityEngine.Random.Range(0, totalWeight);
            DropEntry selected = null;
            foreach (DropEntry drop in enemy.Drops)
            {
                if (drop == null || drop.weight <= 0) continue;
                pickedWeight -= drop.weight;
                if (pickedWeight < 0)
                {
                    selected = drop;
                    break;
                }
            }

            if (selected == null) continue;

            int minQuantity = Mathf.Max(1, selected.minQuantity);
            int maxQuantity = Mathf.Max(minQuantity, selected.maxQuantity);
            int quantity = UnityEngine.Random.Range(minQuantity, maxQuantity + 1);
            ItemData itemData = GameData.GetItem(selected.itemId);
            if (itemData == null)
            {
                Debug.LogWarning($"[Loot] Item not found for id '{selected.itemId}'.");
                continue;
            }

            for (int i = 0; i < quantity; i++)
            {
                Item item = ItemFactory.Create(itemData);
                inventory.AddItem(item);
                lastDroppedItems.Add(item);
                OnItemDropped?.Invoke(item);
                Debug.Log($"[Loot] {enemy.Name}: item obtained = {item.ItemName} (ID: {item.Id}).");
            }
        }
    }

    private void ClearFightState()
    {
        heroes.Clear();
        enemies.Clear();
        turnQueue.Clear();

        actionKind = PlayerActionKind.None;
        chosenAbility = null;
        chosenItem = null;
        chosenTarget = null;
        CurrentEntity = null;
        ActiveHero = null;
        fled = false;
    }

    private void SetState(FightState newState)
    {
        State = newState;
        OnStateChanged?.Invoke(newState);
    }
}