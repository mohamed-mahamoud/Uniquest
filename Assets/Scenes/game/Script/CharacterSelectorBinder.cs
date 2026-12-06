using UnityEngine;
using UnityEngine.UI;

public class CharacterSelectorBinder : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Button firstButton;
    [SerializeField] private Button secondButton;

    private void Start()
    {
        Debug.Log("[Binder] Start exécuté dans " + gameObject.scene.name);

        CharacterSelector selector = CharacterSelector.Instance;
        if (selector == null)
        {
            Debug.LogWarning("[Binder] CharacterSelector introuvable.");
            return;
        }

        selector.SetPanel(panel);
        firstButton.onClick.AddListener(selector.UseFirstCharacter);
        secondButton.onClick.AddListener(selector.UseSecondCharacter);
    }
}