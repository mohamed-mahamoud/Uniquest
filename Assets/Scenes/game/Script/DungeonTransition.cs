using UnityEngine;

public class DungeonTransition : MonoBehaviour
{
    // Target scene to load
    [SerializeField] private string sceneName;

    // Loading scene used between the two scenes
    [SerializeField] private string loadingSceneName = "Scenes/load/loadScene";

    // If true, the player spawns at spawnPosition instead of the default spawn
    [SerializeField] private bool useCustomSpawn = false;

    // Custom spawn position in the target scene
    [SerializeField] private Vector2 spawnPosition;

    private void OnTriggerEnter2D(Collider2D entity)
    {
        // Only the player can use this door
        if (!entity.CompareTag("Player")) return;

        // Entering or leaving the dungeon makes every killed enemy respawn
        DefeatedEnemies.ClearAll();

        SceneLoader.SpawnOverride = useCustomSpawn ? (Vector3)spawnPosition : null;
        SceneLoader.LoadWithLoadingScreen(loadingSceneName, sceneName);
    }
}