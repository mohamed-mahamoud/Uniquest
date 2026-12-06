using UnityEngine;
using UnityEngine.SceneManagement;

public class EnemyEncounter : MonoBehaviour
{
    // Id in enemies.json: 1 = Squelette, 2 = Mage maudit, 3 = Faucheur spectral
    [SerializeField] private string enemyDataId = "1";

    // Fight scene to load
    [SerializeField] private string fightSceneName = "Scenes/Fight/Fight";

    // Unique id of this map enemy, computed once so it never changes
    private string uid;

    // Prevents starting the fight twice
    private bool encounterStarted;

    // This enemy's own collider
    private Collider2D col;

    // Reusable buffer for overlap results
    private readonly Collider2D[] hits = new Collider2D[16];

    private void Awake()
    {
        uid = $"{SceneManager.GetActiveScene().name}|{name}|{Mathf.RoundToInt(transform.position.x)}|{Mathf.RoundToInt(transform.position.y)}";

        // Killed since the player entered the dungeon: do not spawn
        if (DefeatedEnemies.IsDefeated(uid))
        {
            Destroy(gameObject);
            return;
        }

        col = GetComponent<Collider2D>();
    }

    private void Update()
    {
        if (encounterStarted || col == null || !col.enabled) return;

        // Checks overlaps directly, works even without any Rigidbody2D
        int count = col.Overlap(ContactFilter2D.noFilter, hits);
        for (int i = 0; i < count; i++)
        {
            // Only the player starts a fight; walls and chests are ignored silently
            if (hits[i] != null && hits[i].CompareTag("Player"))
            {
                StartFight(hits[i].transform.position);
                return;
            }
        }
    }

    private void StartFight(Vector3 playerPosition)
    {
        encounterStarted = true;
        Debug.Log($"[Encounter] PLAYER touched '{name}' -> enemy id '{enemyDataId}', uid '{uid}'");

        // Stores enemy type, map uid, return scene and player position
        CombatContext.Begin(enemyDataId, uid, SceneManager.GetActiveScene().name, playerPosition);

        FadeTransition.LoadScene(fightSceneName);
    }
}