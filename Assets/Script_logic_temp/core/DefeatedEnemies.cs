using System.Collections.Generic;

public static class DefeatedEnemies
{
    // UIDs of map enemies killed since the player entered the dungeon
    private static readonly HashSet<string> ids = new HashSet<string>();

    // True if this map enemy was already killed
    public static bool IsDefeated(string uid) => ids.Contains(uid);

    // Remembers a killed enemy so it stays gone on the map
    public static void Mark(string uid) => ids.Add(uid);

    // Forgets all kills, so every enemy respawns
    public static void ClearAll() => ids.Clear();
}