using UnityEngine;

public class InventoryHolder : MonoBehaviour
{
    public static InventoryHolder Instance { get; private set; }

    public Inventory inventory = new Inventory();

    public static Inventory GetActiveInventory()
    {
        if (CharacterManager.Instance != null &&
            CharacterManager.Instance.SharedInventory != null)
        {
            return CharacterManager.Instance.SharedInventory;
        }

        return Instance != null ? Instance.inventory : null;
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
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}