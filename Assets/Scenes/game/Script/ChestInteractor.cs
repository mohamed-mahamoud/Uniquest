using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public class ChestInteractor : MonoBehaviour
{
    [Header("Interaction")]
    // Max distance between the player and a chest to open it
    [SerializeField] private float interactRadius = 1.5f;

    [Header("Coffre fermé")]
    [SerializeField] private TileBase closedBottomTile;
    [SerializeField] private TileBase closedTopTile;

    [Header("Coffre ouvert")]
    [SerializeField] private TileBase openedBottomTile;
    [SerializeField] private TileBase openedTopTile;

    [Header("Données")]
    // Optional: falls back to Resources/Data/items.json when empty
    [SerializeField] private TextAsset itemsJson;

    // Keys of the chests already opened (scene name + cell)
    private static readonly HashSet<string> openedChests = new HashSet<string>();

    // Tilemap named "Chest" in the current scene
    private Tilemap chestTilemap;

    private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    private void Start() => FindChestTilemap();

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => FindChestTilemap();

    // Looks for the chest tilemap again after each scene load
    private void FindChestTilemap()
    {
        chestTilemap = null;
        GameObject chestObj = GameObject.Find("Chest");
        if (chestObj != null)
            chestTilemap = chestObj.GetComponent<Tilemap>();

        if (chestTilemap != null)
            RestoreOpenedChests();
    }

    // Re-draws the open tiles of chests already opened in this scene
    private void RestoreOpenedChests()
    {
        string prefix = SceneManager.GetActiveScene().name;

        foreach (string key in openedChests)
        {
            if (!key.StartsWith(prefix + "(")) continue;

            string coords = key.Substring(prefix.Length).Trim('(', ')');
            string[] parts = coords.Split(',');
            if (parts.Length < 3) continue;

            if (int.TryParse(parts[0].Trim(), out int x) &&
                int.TryParse(parts[1].Trim(), out int y) &&
                int.TryParse(parts[2].Trim(), out int z))
            {
                SetOpenedTiles(new Vector3Int(x, y, z));
            }
        }
    }

    private void Update()
    {
        if (Time.timeScale == 0f || chestTilemap == null) return;

        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            TryInteract();
    }

    // Finds the closest chest tile in range and opens it
    private void TryInteract()
    {
        Vector3Int center = chestTilemap.WorldToCell(transform.position);
        Vector3Int bestCell = default;
        float bestDist = float.MaxValue;
        bool found = false;

        for (int x = -3; x <= 3; x++)
        {
            for (int y = -3; y <= 3; y++)
            {
                Vector3Int cell = center + new Vector3Int(x, y, 0);
                if (!chestTilemap.HasTile(cell)) continue;

                float d = Vector2.Distance(transform.position, chestTilemap.GetCellCenterWorld(cell));
                if (d < bestDist && d <= interactRadius)
                {
                    bestDist = d;
                    bestCell = cell;
                    found = true;
                }
            }
        }

        if (found) OpenChest(bestCell);
    }

    // A chest uses two tiles: always work from the bottom one
    private Vector3Int GetBottomCell(Vector3Int cell)
    {
        TileBase tile = chestTilemap.GetTile(cell);
        if ((closedTopTile != null && tile == closedTopTile) ||
            (openedTopTile != null && tile == openedTopTile))
        {
            return cell + Vector3Int.down;
        }
        return cell;
    }

    private void OpenChest(Vector3Int cell)
    {
        Vector3Int bottom = GetBottomCell(cell);

        string key = SceneManager.GetActiveScene().name + bottom;
        if (openedChests.Contains(key))
        {
            Debug.Log("Ce coffre est deja ouvert.");
            return;
        }

        // Checks everything needed BEFORE marking the chest as opened
        Inventory inv = InventoryHolder.GetActiveInventory();
        if (inv == null)
        {
            Debug.LogError("[Chest] No active inventory found.");
            return;
        }

        TextAsset json = GetItemsJson();
        if (json == null)
        {
            Debug.LogError("[Chest] items.json not found (Items Json field empty and Resources/Data/items.json missing).");
            return;
        }

        openedChests.Add(key);
        Debug.Log("Coffre ouvert en " + bottom);

        SetOpenedTiles(bottom);

        // Same seed + same chest = same reward
        System.Random rng = GameSeed.DropRng(key);
        int numGold = rng.Next(101);
        numGold = numGold < 10 ? 10 : numGold;
        int numPotion = rng.Next(4);
        Debug.Log($"Récompenses du coffre : {numGold} gold et {numPotion} potions");

        inv.AddGold(numGold);

        for (int i = 0; i < numPotion; i++)
        {
            Item potion = ItemFactory.CreateByName(json, "Potion de soin");
            if (potion == null)
            {
                Debug.LogWarning("[Chest] 'Potion de soin' not found in items.json.");
                break;
            }
            inv.AddItem(potion);
        }
    }

    // Uses the Inspector field if set, otherwise loads it from Resources
    private TextAsset GetItemsJson()
    {
        if (itemsJson == null)
            itemsJson = Resources.Load<TextAsset>("Data/items");
        return itemsJson;
    }

    // Swaps the closed tiles for the open ones
    private void SetOpenedTiles(Vector3Int bottom)
    {
        Vector3Int top = bottom + Vector3Int.up;

        if (openedBottomTile != null) chestTilemap.SetTile(bottom, openedBottomTile);
        if (openedTopTile != null) chestTilemap.SetTile(top, openedTopTile);
    }
}