using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class FightSceneController : MonoBehaviour
{
    private const string FinalBossId = "4";

    [SerializeField] private FightManager fightManager;
    [SerializeField] private CharacterManager characterManager;
    [SerializeField] private CombatArena arena;
    [SerializeField] private Allies player;
    [SerializeField] private Enemies enemy;
    [SerializeField] private string enemyDataId = "1";
    [SerializeField] private bool createEnemyFromJson = true;
    [Tooltip("Optionnel : sprite fixe du joueur en combat. Sinon, on prend celui vu sur la carte.")]
    [SerializeField] private Sprite playerSpriteOverride;
    [SerializeField] private Button attackButton;
    [SerializeField] private Button defendButton;
    [SerializeField] private Button fleeButton;
    [SerializeField] private Button abilityButton;
    [SerializeField] private Image playerHealthBar;
    [SerializeField] private Image playerManaBar;
    [SerializeField] private Image enemyHealthBar;
    [SerializeField] private TMP_Text playerNameText;
    [SerializeField] private TMP_Text playerLevelText;
    [SerializeField] private TMP_Text enemyNameText;
    [SerializeField] private TMP_Text enemyLevelText;
    [SerializeField] private TMP_Text resultMessageText;

    private bool actionSubmitted;
    private bool waitingForReturnInput;
    private bool gameCompleted;
    private int fightEndedFrame = -1;
    private string mapEnemyUid;   // unique id of the enemy on the map, to make it disappear after a win
    private readonly List<Allies> subscribedHeroes = new List<Allies>();

    public FightManager Manager => fightManager;
    private void Awake()
    {
        if (!string.IsNullOrEmpty(CombatContext.EnemyId))
        {
            enemyDataId = CombatContext.EnemyId;
            CombatContext.EnemyId = null;
        }

        mapEnemyUid = CombatContext.MapEnemyUid;
        CombatContext.MapEnemyUid = null;

        if (fightManager == null)
            fightManager = FindFirstObjectByType<FightManager>();
        if (CharacterManager.Instance != null)
            characterManager = CharacterManager.Instance;
        else if (characterManager == null)
            characterManager = FindFirstObjectByType<CharacterManager>();
        if (arena == null)
            arena = FindFirstObjectByType<CombatArena>();
        if (player == null)
            player = FindObjectsByType<Allies>(FindObjectsSortMode.None).FirstOrDefault();
        if (createEnemyFromJson)
        {
            if (enemy != null)
                Destroy(enemy.gameObject);

            enemy = EnemyFactory.CreateCombatEnemy(enemyDataId);
        }
        else if (enemy == null)
            enemy = FindObjectsByType<Enemies>(FindObjectsSortMode.None).FirstOrDefault();

        attackButton = FindButton(attackButton, "Bouton_Attaque_Modele");
        defendButton = FindButton(defendButton, "Bouton_Defense");
        fleeButton = FindButton(fleeButton, "Bouton_Fuite");
        abilityButton = FindButton(abilityButton, "Bouton_Magie");
        playerHealthBar = FindComponent(playerHealthBar, "Barre_PV_Joueur");
        playerManaBar = FindComponent(playerManaBar, "Barre_PM_Joueur");
        enemyHealthBar = FindComponent(enemyHealthBar, "Barre_PV_Ennemi");
        playerNameText = FindComponent(playerNameText, "Texte_NomJoueur");
        playerLevelText = FindComponent(playerLevelText, "Texte_NiveauJoueur");
        enemyNameText = FindComponent(enemyNameText, "Texte_NomEnnemi");
        enemyLevelText = FindComponent(enemyLevelText, "Texte_NiveauEnnemi");
        resultMessageText = FindComponent(resultMessageText, "Texte_ResultatCombat");
        if (resultMessageText != null)
            resultMessageText.gameObject.SetActive(false);
    }

    private void Start()
    {
        // A scene CharacterManager can be destroyed by the persistent instance
        // during Awake. Resolve it again before choosing the combat hero.
        if (characterManager == null)
            characterManager = FindFirstObjectByType<CharacterManager>();

        if (characterManager != null)
        {
            IReadOnlyList<Allies> selectedHeroes = characterManager.GetSelectedCharacters();
            if (selectedHeroes.Count == 0)
            {
                Allies hero = characterManager.RecruitCharacter("hero");
                if (hero != null)
                    characterManager.SelectCharacter(hero);
                selectedHeroes = characterManager.GetSelectedCharacters();
            }

            if (selectedHeroes.Count > 0)
                player = selectedHeroes[0];
        }

        if (fightManager == null || player == null || enemy == null)
        {
            Debug.LogError("FightSceneController: FightManager, player or enemy is missing.");
            return;
        }

        if (arena != null)
        {
            SetPlayerSprite(player);
            arena.SetEnemy(enemyDataId);   // shows the sprite of the enemy we are fighting
        }
        else
        {
            Debug.LogWarning("FightSceneController: CombatArena introuvable, aucun sprite ne sera affiché.");
        }

        AddListener(defendButton, Defend);
        AddListener(fleeButton, Flee);

        enemy.RestoreFull();

        IReadOnlyList<Allies> heroes = characterManager != null
            ? characterManager.GetSelectedCharacters()
            : new List<Allies> { player };

        if (!fightManager.StartFight(heroes, new List<Enemies> { enemy }))
            Debug.LogError("FightSceneController: could not start the fight.");
        else
        {
            if (fightManager.HeroTeam.Count > 0)
                player = fightManager.HeroTeam[0];

            foreach (Allies hero in fightManager.HeroTeam)
                SubscribeHeroEvents(hero);

            Debug.Log($"[Fight] Héros chargé : {string.Join(", ", fightManager.HeroTeam.Select(hero => hero.Name))}");
            Debug.Log($"[Fight] Capacités disponibles : {player.Abilities.Count}");
        }
    }

    private void Update()
    {
        Allies actingHero = GetActingHero();
        bool playerTurn = fightManager != null &&
                          fightManager.IsFighting &&
                          fightManager.State == FightState.PlayerTurn &&
                          actingHero != null;
        bool hasAbilities = actingHero != null && actingHero.Abilities.Any(a => a != null);

        SetInteractable(defendButton, playerTurn && !actionSubmitted);
        SetInteractable(fleeButton, playerTurn && !actionSubmitted && fightManager.CanFlee);
        SetInteractable(abilityButton, playerTurn && !actionSubmitted &&
                                      hasAbilities);
        SetInteractable(attackButton, playerTurn && !actionSubmitted);
        RefreshHud();

        if (waitingForReturnInput &&
            Time.frameCount > fightEndedFrame &&
            AnyInputPressedThisFrame())
        {
            ReturnToMap();
        }
    }

    private static bool AnyInputPressedThisFrame()
    {
        bool mouse = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        bool key = Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame;
        return mouse || key;
    }

    private void OnEnable()
    {
        if (fightManager != null)
        {
            fightManager.OnTurnStarted += HandleTurnStarted;
            fightManager.OnActionPerformed += HandleActionPerformed;
            SubscribeDotDamage(enemy);
            SubscribeCriticalHits(enemy);
            fightManager.OnDefended += HandleDefended;
            fightManager.OnFleeFailed += HandleFleeFailed;
            fightManager.OnFightEnded += HandleFightEnded;
            fightManager.OnActiveHeroChanged += HandleActiveHeroChanged;
        }
        if (enemy != null)
            enemy.OnBossPhaseChanged += HandleBossPhaseChanged;
    }

    private void HandleTurnStarted(Entity entity)
    {
        actionSubmitted = false;
        Log($"Tour de {DisplayName(entity)}.");
    }

    private void HandleActiveHeroChanged(Allies previousHero, Allies nextHero)
    {
        if (previousHero != null)
            Log($"{DisplayName(previousHero)} est K.O.");
        if (nextHero != null)
        {
            Log($"{DisplayName(nextHero)} entre au combat.");
            SetPlayerSprite(nextHero);
        }

        RefreshHud();
    }

    private void SetPlayerSprite(Allies hero)
    {
        if (arena == null || hero == null)
            return;

        Sprite sprite = CombatSprites.GetCharacterSprite(hero.CharacterId);
        if (sprite == null)
            sprite = playerSpriteOverride != null ? playerSpriteOverride : CombatSprites.PlayerSprite;

        if (sprite == null)
        {
            Debug.LogWarning($"FightSceneController: no combat sprite registered for '{hero.CharacterId}'.");
            return;
        }

        arena.SetPlayer(sprite);
    }

    private void HandleActionPerformed(Entity user, Ability ability, IReadOnlyList<Entity> targets)
    {
        string action = ability == null ? "attaque basique" : ability.AbilityName;
        string targetNames = string.Join(", ", targets.Select(target =>
            $"{DisplayName(target)} ({target.Health}/{target.MaxHealth} PV)"));
        Log($"{DisplayName(user)} utilise {action} sur {targetNames}.");

        if (ability != null && ability.DotEffect != null)
        {
            DotEffect dot = ability.DotEffect;
            Log($"{targetNames} est affecte par le DoT {dot.DotType} " +
                $"({dot.DamagePerTurn} degats/tour, {dot.TurnsLeft} tours).");
        }

        RefreshHud();
    }

    private void HandleDotDamage(Entity entity, DotType dotType, int damage)
    {
        Log($"{DisplayName(entity)} subit {damage} degats de DoT ({dotType}) " +
            $"({entity.Health}/{entity.MaxHealth} PV).");
        RefreshHud();
    }

    private void HandleDefended(Entity entity)
    {
        Log($"{DisplayName(entity)} se defend.");
    }

    private void HandleFleeFailed(Entity entity)
    {
        Log($"{DisplayName(entity)} n'a pas reussi a fuir.");
    }

    private void HandleBossPhaseChanged(Enemies boss, BossPhase phase, int phaseNumber)
    {
        Log($"{DisplayName(boss)} passe à la phase {phaseNumber}.");
        if (arena != null && !string.IsNullOrWhiteSpace(phase.SpriteName))
            arena.SetEnemySprite(phase.SpriteName);

        RefreshHud();
    }

    private void HandleFightEnded(FightState result)
    {
        Log($"Combat termine : {result}.");
        gameCompleted = result == FightState.Won &&
                        enemy != null &&
                        enemy.IsBoss &&
                        enemyDataId == FinalBossId;

        // Victory: the enemy stays dead on the map until the player re-enters the dungeon
        if (result == FightState.Won && !string.IsNullOrEmpty(mapEnemyUid))
            DefeatedEnemies.Mark(mapEnemyUid);

        ShowFightResult(result);
        if (result == FightState.Won ||
            result == FightState.Lost ||
            result == FightState.Fled)
        {
            waitingForReturnInput = true;
            fightEndedFrame = Time.frameCount;
            Log(gameCompleted
                ? "Cliquez ou appuyez sur une touche pour retourner au menu principal."
                : "Cliquez ou appuyez sur une touche pour revenir à la carte.");
        }
    }

    private void ShowFightResult(FightState result)
    {
        if (resultMessageText == null || fightManager == null)
            return;

        string message;
        if (gameCompleted)
        {
            message = $"FÉLICITATIONS !\nTu as vaincu Vhaldrak.\n" +
                      $"Tu as terminé le jeu !\nXP : +{fightManager.LastExperienceReward}\n" +
                      $"Gold : +{fightManager.LastGoldReward}";
            resultMessageText.rectTransform.sizeDelta = new Vector2(640f, 300f);
            resultMessageText.rectTransform.anchoredPosition = Vector2.zero;
            resultMessageText.alignment = TextAlignmentOptions.Center;
            resultMessageText.fontSize = 28f;
        }
        else
        {
            message = result == FightState.Won
                ? $"VICTOIRE !\nXP : +{fightManager.LastExperienceReward}\n" +
                  $"Gold : +{fightManager.LastGoldReward}"
                : result == FightState.Lost
                    ? "DEFAITE"
                    : "FUITE";
        }

        if (fightManager.LastDroppedItems.Count > 0)
        {
            string drops = string.Join("\n", fightManager.LastDroppedItems
                .Where(item => item != null)
                .GroupBy(item => item.Id)
                .Select(group => $"{group.First().ItemName} x{group.Count()}"));
            message += $"\n\nObjets obtenus :\n{drops}";
        }
        else if (result == FightState.Won)
        {
            message += "\n\nAucun objet obtenu";
        }

        message += gameCompleted
            ? "\n\nCliquez ou appuyez sur une touche pour retourner au menu principal"
            : "\n\nCliquez ou appuyez sur une touche pour continuer";
        resultMessageText.text = message;
        resultMessageText.gameObject.SetActive(true);
    }

    // Returns to the scene the fight started from, with a fade instead of a loading screen
    private void ReturnToMap()
   {
    waitingForReturnInput = false;
     string destination = gameCompleted
         ? "Scenes/MainMenu/MainMenu"
         : CombatContext.ReturnScene;
     FadeTransition.LoadScene(destination);
   }

    private static void Log(string message)
    {
        Debug.Log($"[Combat] {message}");
    }

    private void OnDestroy()
    {
        if (fightManager != null)
        {
            fightManager.OnTurnStarted -= HandleTurnStarted;
            fightManager.OnActionPerformed -= HandleActionPerformed;
            UnsubscribeDotDamage(enemy);
            UnsubscribeCriticalHits(enemy);
            fightManager.OnDefended -= HandleDefended;
            fightManager.OnFleeFailed -= HandleFleeFailed;
            fightManager.OnFightEnded -= HandleFightEnded;
            fightManager.OnActiveHeroChanged -= HandleActiveHeroChanged;
        }
        if (enemy != null)
            enemy.OnBossPhaseChanged -= HandleBossPhaseChanged;
        foreach (Allies hero in subscribedHeroes)
        {
            UnsubscribeDotDamage(hero);
            UnsubscribeCriticalHits(hero);
        }
        subscribedHeroes.Clear();

        RemoveListener(defendButton, Defend);
        RemoveListener(fleeButton, Flee);
    }

    private void SubscribeDotDamage(Entity entity)
    {
        if (entity != null)
            entity.OnDotDamage += HandleDotDamage;
    }

    private void UnsubscribeDotDamage(Entity entity)
    {
        if (entity != null)
            entity.OnDotDamage -= HandleDotDamage;
    }

    private void SubscribeCriticalHits(Entity entity)
    {
        if (entity != null)
            entity.OnCriticalHit += HandleCriticalHit;
    }

    private void UnsubscribeCriticalHits(Entity entity)
    {
        if (entity != null)
            entity.OnCriticalHit -= HandleCriticalHit;
    }

    private void HandleCriticalHit(Entity attacker, Entity target, int damage)
    {
        Log($"COUP CRITIQUE ! {DisplayName(attacker)} inflige {damage} degats " +
            $"a {DisplayName(target)}.");
    }

    public void BasicAttack()
    {
        Allies actingHero = GetActingHero();
        if (actingHero == null)
        {
            Debug.Log($"FightSceneController: attaque refusée, état={fightManager.State}, entité={fightManager.CurrentEntity?.Name}");
            return;
        }

        if (!fightManager.SubmitPlayerAction(null, enemy))
            Debug.LogWarning("FightSceneController: attaque refusée par FightManager.");
        else
            actionSubmitted = true;
    }

    public void UseFirstAbility()
    {
        UseAbilityAt(0);
    }

    public void UseSecondAbility()
    {
        UseAbilityAt(1);
    }

    public void UseItem(Item item)
    {
        Allies actingHero = GetActingHero();
        if (actingHero == null || item == null)
            return;

        if (!fightManager.SubmitItemAction(item, actingHero))
            Debug.LogWarning($"FightSceneController: objet refuse ({item.ItemName}).");
        else
            actionSubmitted = true;
    }

    public void UseAbility(int index)
    {
        UseAbilityAt(index);
    }

    public IReadOnlyList<Ability> PlayerAbilities()
    {
        Allies hero = GetActingHero() ?? GetDisplayedHero();
        if (hero != null)
            return hero.Abilities;

        return new List<Ability>();
    }

    private void UseAbilityAt(int index)
    {
        Allies actingHero = GetActingHero();
        if (actingHero == null ||
            index < 0 ||
            index >= actingHero.Abilities.Count)
        {
            Debug.LogWarning($"FightSceneController: capacité impossible, index={index}, tour={fightManager.CurrentEntity?.Name}.");
            return;
        }

        Ability ability = actingHero.Abilities[index];
        if (ability != null)
        {
            Entity target = ability.TargetType == TargetType.Self ||
                            ability.TargetType == TargetType.SingleAlly
                ? actingHero
                : ability.TargetType == TargetType.SingleEnemy ? enemy : null;
            if (!fightManager.SubmitPlayerAction(ability, target))
                Debug.LogWarning($"FightSceneController: capacité refusée ({ability.AbilityName}).");
            else
                actionSubmitted = true;
        }
    }

    public void Defend()
    {
        if (GetActingHero() != null)
            fightManager.SubmitDefend();
    }

    public void Flee()
    {
        if (GetActingHero() != null)
            fightManager.SubmitFlee();
    }

    private Allies GetActingHero()
    {
        if (fightManager == null || fightManager.State != FightState.PlayerTurn)
            return null;

        Allies actingHero = fightManager.CurrentEntity as Allies;
        return actingHero != null && !actingHero.IsDefeated()
            ? actingHero
            : null;
    }

    private Allies GetDisplayedHero()
    {
        if (fightManager != null)
        {
            Allies currentHero = fightManager.CurrentEntity as Allies;
            if (currentHero != null && !currentHero.IsDefeated())
                return currentHero;

            Allies livingHero = fightManager.HeroTeam
                .FirstOrDefault(hero => hero != null && !hero.IsDefeated());
            if (livingHero != null)
                return livingHero;
        }

        return player;
    }

    private void SubscribeHeroEvents(Allies hero)
    {
        if (hero == null || subscribedHeroes.Contains(hero))
            return;

        subscribedHeroes.Add(hero);
        SubscribeDotDamage(hero);
        SubscribeCriticalHits(hero);
    }

    private void RefreshHud()
    {
        Allies displayedHero = GetDisplayedHero();
        if (displayedHero == null || enemy == null)
            return;

        SetBar(playerHealthBar, displayedHero);
        SetManaBar(playerManaBar, displayedHero);
        SetBar(enemyHealthBar, enemy);
        SetText(playerNameText, DisplayName(displayedHero));
        SetText(playerLevelText, $"Niv. {displayedHero.Level}");
        SetText(enemyNameText, DisplayName(enemy));
        SetText(enemyLevelText, $"Niv. {enemy.Level}");

        // The enemy sprite disappears as soon as it is dead
        if (enemy.IsDefeated() && arena != null)
            arena.HideEnemy();
    }

    private static string DisplayName(Entity entity)
    {
        return string.IsNullOrEmpty(entity.Name) ? entity.gameObject.name : entity.Name;
    }

    private static void SetBar(Image bar, Entity entity)
    {
        if (bar == null || entity == null)
            return;

        float ratio = entity.MaxHealth > 0
            ? Mathf.Clamp01((float)entity.Health / entity.MaxHealth)
            : 0f;

        bar.rectTransform.pivot = new Vector2(0f, 0.5f);
        bar.rectTransform.localScale = new Vector3(ratio, 1f, 1f);
    }

    private static void SetManaBar(Image bar, Allies ally)
    {
        if (bar == null || ally == null)
            return;

        float ratio = ally.MaxMana > 0
            ? Mathf.Clamp01((float)ally.Mana / ally.MaxMana)
            : 0f;

        bar.rectTransform.pivot = new Vector2(0f, 0.5f);
        bar.rectTransform.localScale = new Vector3(ratio, 1f, 1f);
    }

    private static void SetText(TMP_Text text, string value)
    {
        if (text != null)
            text.text = value;
    }

    private static void SetInteractable(Button button, bool value)
    {
        if (button != null)
            button.interactable = value;
    }

    private static Button FindButton(Button current, string objectName)
    {
        if (current != null)
            return current;

        return Resources.FindObjectsOfTypeAll<Button>()
            .FirstOrDefault(button => button.gameObject.name == objectName &&
                                      button.gameObject.scene.IsValid());
    }

    private static T FindComponent<T>(T current, string objectName) where T : Component
    {
        if (current != null)
            return current;

        return Resources.FindObjectsOfTypeAll<T>()
            .FirstOrDefault(component => component.gameObject.name == objectName &&
                                         component.gameObject.scene.IsValid());
    }

    private static void AddListener(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button != null)
            button.onClick.AddListener(action);
    }

    private static void RemoveListener(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button != null)
            button.onClick.RemoveListener(action);
    }
}