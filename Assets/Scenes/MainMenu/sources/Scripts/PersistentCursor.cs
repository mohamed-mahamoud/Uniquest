using UnityEngine;

public class PersistentCursor : MonoBehaviour
{
    private static PersistentCursor instance;

    [SerializeField] private RectTransform cursorImage;

    void Awake()
    {
        // Évite les doublons si on revient au Main Menu
        if (instance != null)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        Cursor.lockState = CursorLockMode.Confined;
    }

    void Update()
    {
        Cursor.visible = false; 
        cursorImage.position = Input.mousePosition;
    }
}