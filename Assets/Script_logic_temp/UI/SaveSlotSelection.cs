using UnityEngine;

public static class SaveSlotSelection
{
    private const string Key = "LastSlot";

    public static int Selected { get; private set; } = PlayerPrefs.GetInt(Key, -1);
    public static bool HasSelection => Selected >= 0;

    public static void Select(int index)
    {
        Selected = index;
        PlayerPrefs.SetInt(Key, index);
        PlayerPrefs.Save();
    }
}