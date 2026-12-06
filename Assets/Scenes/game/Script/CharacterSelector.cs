using UnityEngine;
using UnityEngine.InputSystem;

public class CharacterSelector : MonoBehaviour
{
    [SerializeField] private GameObject characterSelector;
    [Header("Character IDs")]
    [SerializeField] private string firstCharacterId = "hero";
    [SerializeField] private string secondCharacterId = "brun";
    [SerializeField] private Sprite firstCombatSprite;
    [SerializeField] private Sprite secondCombatSprite;

    [Header("Animations")]
    [SerializeField] private Animator playerAnimator;
    [SerializeField] private RuntimeAnimatorController firstController;
    [SerializeField] private RuntimeAnimatorController secondController;
    [Header("Scale")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private Vector3 firstScale = Vector3.one;
    [SerializeField] private Vector3 secondScale = Vector3.one;
    public static CharacterSelector Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        CombatSprites.RegisterCharacterSprite(firstCharacterId, firstCombatSprite);
        CombatSprites.RegisterCharacterSprite(secondCharacterId, secondCombatSprite);

        CharacterManager manager = CharacterManager.Instance;
        if (manager == null || manager.ActiveCharacter == null)
            return;

        ApplyVisuals(manager.ActiveCharacter.CharacterId);
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame)
        {
            Debug.Log("[CharacterSelector] T pressé");
            Toggle();
        }
            
    }
    public void SetPanel(GameObject panel)
    {
        characterSelector = panel;
        Debug.Log($"[CharacterSelector] Panel reçu : {panel.name}", panel);
    } 

    public void Toggle()
    {
        if (characterSelector == null)
        {
            Debug.LogWarning("[CharacterSelector] Aucun panneau relié pour cette scène.");
            return;
        }
        characterSelector.SetActive(!characterSelector.activeSelf);
    }

    public void UseFirstCharacter()
    {
        SelectCharacter(firstCharacterId, firstController, firstScale);
    }

    public void UseSecondCharacter()
    {
        SelectCharacter(secondCharacterId, secondController, secondScale);
    }

    private void SelectCharacter(
        string characterId,
        RuntimeAnimatorController controller,
        Vector3 scale)
    {
        CharacterManager manager = CharacterManager.Instance;
        if (manager == null)
        {
            Debug.LogWarning("[CharacterSelector] CharacterManager is not available.");
            return;
        }

        Allies character = null;
        foreach (Allies available in manager.AvailableCharacters)
        {
            if (available != null && available.CharacterId == characterId)
            {
                character = available;
                break;
            }
        }

        if (character == null || !manager.SetActiveCharacter(character))
        {
            Debug.LogWarning($"[CharacterSelector] Character '{characterId}' is not in the selected team.");
            return;
        }

        SetAnimations(controller);
        SetScale(scale);
        Close();
    }

    private void ApplyVisuals(string characterId)
    {
        if (characterId == firstCharacterId)
        {
            SetAnimations(firstController);
            SetScale(firstScale);
        }
        else if (characterId == secondCharacterId)
        {
            SetAnimations(secondController);
            SetScale(secondScale);
        }
    }

    private void SetAnimations(RuntimeAnimatorController controller)
    {
        if (playerAnimator == null || controller == null) return;
        if (playerAnimator.runtimeAnimatorController == controller) return;

        float h = playerAnimator.GetFloat("Horizontal");
        float v = playerAnimator.GetFloat("Vertical");

        playerAnimator.runtimeAnimatorController = controller;

        playerAnimator.SetFloat("Horizontal", h);
        playerAnimator.SetFloat("Vertical", v);

        //characterSelector.SetActive(false);
    }

    private void SetScale(Vector3 scale)
    {
        if (playerTransform != null)
            playerTransform.localScale = scale;
    }

    private void Close()
    {
        if (characterSelector != null)
            characterSelector.SetActive(false);
    }
}