using System;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SaveSystem
{
    public const int SlotCount = 3;

    // Editor only: saves go into the project, next to items.json and enemies.json
    private const string EditorFolder = "Script_logic_temp/Data/json/ressource";
    // Built game: saves go into the player's user data folder
    private const string BuildFolder = "Saves";

    // data waiting to be applied after the scene has loaded
    public static SaveData Pending { get; private set; }

    private static string Folder
    {
        get
        {
#if UNITY_EDITOR
            return Path.Combine(Application.dataPath, EditorFolder);
#else
            return Path.Combine(Application.persistentDataPath, BuildFolder);
#endif
        }
    }

    // To call on the "play" button
    public static void NewGame() => Pending = null;

    public static bool IsValidSlot(int slot) => slot >= 0 && slot < SlotCount;

    private static string FindFile(int slot)
    {
        if (!IsValidSlot(slot)) return null;

        if (!Directory.Exists(Folder))
        {
            Debug.LogWarning($"[Save] Folder not found: {Folder}");
            return null;
        }

        string[] files = Directory.GetFiles(Folder, $"slot_{slot + 1}_*.json");
        Debug.Log($"[Save] Looking in {Folder}: {files.Length} file(s) for slot {slot + 1}");
        return files.Length > 0 ? files[0] : null;
    }

    public static bool Exists(int slot) => FindFile(slot) != null;

    public static bool Save(SaveData data, int slot)
    {
        if (!IsValidSlot(slot))
        {
            Debug.LogError("[Save] Invalid slot: " + slot);
            return false;
        }

        Directory.CreateDirectory(Folder);

        DateTime now = DateTime.Now;
        data.saveDate = now.ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture);

        string stamp = now.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture);
        string path = Path.Combine(Folder, $"slot_{slot + 1}_{stamp}.json");
        string tmp = path + ".tmp";

        string oldFile = FindFile(slot);

        File.WriteAllText(tmp, JsonUtility.ToJson(data, true));
        if (File.Exists(path)) File.Delete(path);
        File.Move(tmp, path);

        if (oldFile != null && oldFile != path && File.Exists(oldFile))
            File.Delete(oldFile);

        RefreshEditor();
        Debug.Log("[Save] File written: " + path);
        return true;
    }

    // Returns null if the slot is empty
    public static SaveData Read(int slot)
    {
        string file = FindFile(slot);
        if (file == null) return null;

        return JsonUtility.FromJson<SaveData>(File.ReadAllText(file));
    }

    public static void LoadGame(int slot)
    {
        SaveData data = Read(slot);
        if (data == null)
        {
            Debug.LogWarning("[Save] Empty slot: " + (slot + 1));
            return;
        }

        Pending = data;
        SceneManager.LoadScene(data.sceneName);
    }

    public static void Delete(int slot)
    {
        string file = FindFile(slot);
        if (file != null) File.Delete(file);
        RefreshEditor();
    }

    public static void ClearPending() => Pending = null;

    // Makes the new file appear in the Project window
    private static void RefreshEditor()
    {
#if UNITY_EDITOR
        UnityEditor.AssetDatabase.Refresh();
#endif
    }
}