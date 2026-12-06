using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInventory : MonoBehaviour
{
    [Header("Panneaux")]
    [SerializeField] private GameObject inventoryPanel;
    [SerializeField] private GameObject descriptionPanel;

    [Header("Liste")]
    [SerializeField] private Transform slotContainer;
    [SerializeField] private ItemSlotUI slotPrefab;
    [SerializeField] private TMP_Text goldText;

    [Header("Description")]
    [SerializeField] private TMP_Text descriptionBody;

    // Inventory data, owned by the persistent player
    private Inventory inv;

    // Item currently shown in the description panel
    private Item selected;

    // Last values displayed, used to detect changes without events
    private int shownGold = -1;
    private int shownItemCount = -1;

    private void Start()
    {
        TryBind();
    }

    private void OnDestroy()
    {
        // Unsubscribes so the persistent inventory never calls a destroyed UI
        if (inv != null) inv.OnChanged -= Refresh;
    }

    // Connects to the persistent inventory (retried each frame until found)
    private bool TryBind()
    {
        Inventory activeInventory = InventoryHolder.GetActiveInventory();
        if (activeInventory == null) return false;
        if (inv == activeInventory) return true;

        if (inv != null)
            inv.OnChanged -= Refresh;

        inv = activeInventory;
        inv.OnChanged += Refresh;
        Refresh();
        return true;
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.iKey.wasPressedThisFrame)
            Toggle();

        if (!TryBind()) return;

        // Gold and item changes that do not raise OnChanged (e.g. chest rewards)
        if (inv.gold != shownGold || inv.Items.Count() != shownItemCount)
            Refresh();
    }

    public void Toggle()
    {
        // Missing panel in this scene: nothing to open
        if (inventoryPanel == null) return;

        bool open = !inventoryPanel.activeSelf;
        inventoryPanel.SetActive(open);
        if (!open && descriptionPanel != null) descriptionPanel.SetActive(false);

        // Always show fresh data when opening
        if (open) Refresh();
    }

    private void Refresh()
    {
        // UI references missing in this scene: skip instead of crashing
        if (inv == null || goldText == null || slotContainer == null || slotPrefab == null) return;

        shownGold = inv.gold;
        shownItemCount = inv.Items.Count();
        goldText.text = inv.gold.ToString();

        // Clears the list
        foreach (Transform child in slotContainer)
            Destroy(child.gameObject);

        // One slot per item type, with its quantity
        foreach (var group in inv.Items.GroupBy(i => i.ItemName))
        {
            Item item = group.First();
            ItemSlotUI slot = Instantiate(slotPrefab, slotContainer);
            slot.Setup(item, group.Count(), ShowDescription);
        }

        // Closes the description if the item no longer exists
        if (selected != null && descriptionPanel != null && !inv.HasItem(selected))
            descriptionPanel.SetActive(false);
    }

    private void ShowDescription(Item item)
    {
        selected = item;
        if (descriptionPanel != null) descriptionPanel.SetActive(true);
        if (descriptionBody != null) descriptionBody.text = item.Description;
    }

    public void UseSelected()
    {
        if (selected == null || inv == null) return;

        // TODO: apply the item effect
        inv.RemoveItem(selected);
    }
}