using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CombatUI : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject menuActions;
    [SerializeField] private GameObject panelAttaques;
    [SerializeField] private GameObject panelMagic;
    [SerializeField] private GameObject panelInventaire;

    [Header("Main menu buttons")]
    [SerializeField] private Button boutonAttaque;
    [SerializeField] private Button boutonMagic;
    [SerializeField] private Button boutonObjet;

    [Header("Back buttons (inside each panel)")]
    [SerializeField] private Button retourAttaques;
    [SerializeField] private Button retourMagic;
    [SerializeField] private Button retourInventaire;
    [SerializeField] private Transform magicList;
    [SerializeField] private Button magicButtonTemplate;
    [SerializeField] private Transform inventoryList;
    [SerializeField] private Button itemButtonTemplate;

    [Header("Test inventory")]
    [SerializeField] private bool addTestItemOnStart;
    [SerializeField] private string testItemId = "1";
    [SerializeField, Min(1)] private int testItemQuantity = 1;

    private FightSceneController fightSceneController;
    private readonly List<GameObject> generatedButtons = new List<GameObject>();
    private readonly List<GameObject> generatedItemButtons = new List<GameObject>();

    private void Awake()
    {
        fightSceneController = FindFirstObjectByType<FightSceneController>();
        boutonMagic = boutonMagic != null ? boutonMagic : FindButton("Bouton_Magie");
        panelMagic = panelMagic != null ? panelMagic : FindObject("Panel_Magie");
        retourMagic = retourMagic != null ? retourMagic : FindButtonUnder(panelMagic, "Bouton_Retour");
        magicList = magicList != null ? magicList : FindTransformUnder(panelMagic, "Liste");
        magicButtonTemplate = magicButtonTemplate != null
            ? magicButtonTemplate
            : FindButtonUnder(magicList != null ? magicList.gameObject : null, "Bouton_Attaque_Modele");
        inventoryList = inventoryList != null
            ? inventoryList
            : FindTransformUnder(panelInventaire, "Liste");
        itemButtonTemplate = itemButtonTemplate != null
            ? itemButtonTemplate
            : FindButtonUnder(inventoryList != null ? inventoryList.gameObject : null, "Bouton_Objet_Modele");
    }

    private void BuildInventoryList()
    {
        if (inventoryList == null || itemButtonTemplate == null ||
            CharacterManager.Instance == null || fightSceneController == null)
            return;

        foreach (GameObject button in generatedItemButtons)
            Destroy(button);
        generatedItemButtons.Clear();

        itemButtonTemplate.gameObject.SetActive(false);
        foreach (Item item in CharacterManager.Instance.SharedInventory.Items)
        {
            if (item == null) continue;

            Button button = Instantiate(itemButtonTemplate, inventoryList);
            button.gameObject.SetActive(true);
            TMP_Text label = button.GetComponentInChildren<TMP_Text>();
            if (label != null)
                label.text = $"{item.ItemName} x{CharacterManager.Instance.SharedInventory.CountOf(item)}";

            button.onClick.AddListener(() => fightSceneController.UseItem(item));
            button.onClick.AddListener(ShowMenu);
            generatedItemButtons.Add(button.gameObject);
        }
    }

    private IEnumerator Start()
    {
        AddTestItemOnStart();
        boutonAttaque.onClick.AddListener(ShowAttacks);
        boutonMagic.onClick.AddListener(ShowMagic);
        boutonObjet.onClick.AddListener(ShowInventory);
        retourAttaques.onClick.AddListener(ShowMenu);
        retourMagic.onClick.AddListener(ShowMenu);
        retourInventaire.onClick.AddListener(ShowMenu);

        // FightSceneController resolves the JSON hero in its Start method.
        // Wait one frame so the buttons never use the scene placeholder abilities.
        yield return null;
        BuildMagicList();
        ShowMenu();
    }

    // Adds a test item to the player's inventory at the start of the game, if enabled.
    private void AddTestItemOnStart()
    {
        if (!addTestItemOnStart || CharacterManager.Instance == null)
            return;

        ItemData data = GameData.GetItem(testItemId);
        if (data == null)
            return;

        for (int i = 0; i < testItemQuantity; i++)
            CharacterManager.Instance.SharedInventory.AddItem(ItemFactory.Create(data));

        Debug.Log($"[Inventory Test] {testItemQuantity} objet(s) ajouté(s), ID: {testItemId}.");
    }

    private void OnDestroy()
    {
        boutonAttaque.onClick.RemoveListener(ShowAttacks);
        boutonMagic.onClick.RemoveListener(ShowMagic);
        boutonObjet.onClick.RemoveListener(ShowInventory);
        retourAttaques.onClick.RemoveListener(ShowMenu);
        retourMagic.onClick.RemoveListener(ShowMenu);
        retourInventaire.onClick.RemoveListener(ShowMenu);

        foreach (GameObject button in generatedButtons)
            Destroy(button);
        foreach (GameObject button in generatedItemButtons)
            Destroy(button);
    }

    public void ShowMenu() => Show(menu: true);
    public void ShowAttacks() => Show(attacks: true);
    public void ShowMagic()
    {
        BuildMagicList();
        Show(magic: true);
    }
    public void ShowInventory()
    {
        BuildInventoryList();
        Show(inventory: true);
    }

    private void Show(bool menu = false, bool attacks = false, bool magic = false, bool inventory = false)
    {
        menuActions.SetActive(menu);
        panelAttaques.SetActive(attacks);
        panelMagic.SetActive(magic);
        panelInventaire.SetActive(inventory);
    }

    private void BuildMagicList()
    {
        if (magicList == null || magicButtonTemplate == null || fightSceneController == null)
            return;

        foreach (GameObject button in generatedButtons)
            Destroy(button);
        generatedButtons.Clear();

        magicButtonTemplate.gameObject.SetActive(false);
        IReadOnlyList<Ability> abilities = fightSceneController.PlayerAbilities();
        for (int index = 0; index < abilities.Count; index++)
        {
            Ability ability = abilities[index];
            if (ability == null)
                continue;

            Button button = Instantiate(magicButtonTemplate, magicList);
            button.gameObject.SetActive(true);
            TMP_Text label = button.GetComponentInChildren<TMP_Text>();
            if (label != null)
            {
                string abilityName = string.IsNullOrWhiteSpace(ability.AbilityName)
                    ? ability.name
                    : ability.AbilityName;
                label.text = $"{abilityName} ({ability.ManaCost} PM)";
            }

            int abilityIndex = index;
            button.onClick.AddListener(() => fightSceneController.UseAbility(abilityIndex));
            button.onClick.AddListener(ShowMenu);
            generatedButtons.Add(button.gameObject);
        }
    }

    private static Button FindButton(string objectName)
    {
        return Resources.FindObjectsOfTypeAll<Button>()
            .FirstOrDefault(button => button.gameObject.name == objectName &&
                                      button.gameObject.scene.IsValid());
    }

    private static GameObject FindObject(string objectName)
    {
        return Resources.FindObjectsOfTypeAll<Transform>()
            .FirstOrDefault(transform => transform.name == objectName &&
                                         transform.gameObject.scene.IsValid())?.gameObject;
    }

    private static Button FindButtonUnder(GameObject parent, string objectName)
    {
        return parent == null ? null : parent.GetComponentsInChildren<Button>(true)
            .FirstOrDefault(button => button.gameObject.name == objectName);
    }

    private static Transform FindTransformUnder(GameObject parent, string objectName)
    {
        return parent == null ? null : parent.GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(transform => transform.name == objectName);
    }
}