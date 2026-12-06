using UnityEngine;
using UnityEngine.SceneManagement;

public class PersistentPlayer : MonoBehaviour
{
    // Single player instance that survives scene loads
    public static PersistentPlayer Instance { get; private set; }

    private void Awake()
    {
        // A duplicate player from a freshly loaded scene is destroyed
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // No placement in the loading scene or in the fight scene
        if (scene.name == "loadScene" || scene.name == "Fight") return;

        //  Back from a fight: put the player where the fight started
        if (CombatContext.TryConsumeReturnPosition(out Vector3 returnPos))
        {
            returnPos.z = 0f;
            transform.position = returnPos;
            SceneLoader.SpawnOverride = null;
            return;
        }

        //  Door with a custom spawn position
        if (SceneLoader.SpawnOverride.HasValue)
        {
            transform.position = SceneLoader.SpawnOverride.Value;
            SceneLoader.SpawnOverride = null;
            return;
        }

        // default: the PlayerSpawn object of the new scene
        GameObject spawn = GameObject.Find("PlayerSpawn");
        if (spawn != null)
            transform.position = spawn.transform.position;
    }
}