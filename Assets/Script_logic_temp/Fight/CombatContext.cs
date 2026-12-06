using UnityEngine;

// Data passed from the map scene to the Fight scene (and back)
public static class CombatContext
{
    // Id of the enemy in enemies.json (set before loading the Fight scene)
    public static string EnemyId { get; set; }

    // Unique id of the enemy placed on the map, used to make it disappear after a win
    public static string MapEnemyUid { get; set; }

    // Scene to load when the fight ends
    public static string ReturnScene { get; set; }

    private static Vector3 returnPosition;
    private static bool hasReturnPosition;

    // Convenience method: sets everything in one call
    public static void Begin(string enemyId, string mapEnemyUid, string returnScene, Vector3 playerPosition)
    {
        EnemyId = enemyId;
        MapEnemyUid = mapEnemyUid;
        ReturnScene = returnScene;
        returnPosition = playerPosition;
        hasReturnPosition = true;
    }

    // Stores the player position to put the player back after the fight
    public static void SetReturnPosition(Vector3 position)
    {
        returnPosition = position;
        hasReturnPosition = true;
    }

    // The map player calls this on Start to be put back where the fight started
    public static bool TryConsumeReturnPosition(out Vector3 position)
    {
        position = returnPosition;
        bool had = hasReturnPosition;
        hasReturnPosition = false;
        return had;
    }
}