using UnityEngine;
using UnityEngine.SceneManagement;

public class MapEnemy : MonoBehaviour
{
    [SerializeField] private string enemyId = "squelette";   // same id as in enemies.json
    [SerializeField] private string fightScene = "Fight";
    [Tooltip("Leave empty: built from scene name + start position. Fill it if the enemy moves.")]
    [SerializeField] private string manualUid;

    private string uid;

    private void Awake()
    {
        if (!string.IsNullOrEmpty(manualUid))
        {
            uid = manualUid;
            return;
        }

        Vector3 p = transform.position;
        uid = $"{SceneManager.GetActiveScene().name}_{enemyId}_{Mathf.RoundToInt(p.x * 10)}_{Mathf.RoundToInt(p.y * 10)}";
    }

    private void Start()
    {
        // Killed earlier in this dungeon run: stay hidden
        if (DefeatedEnemies.IsDefeated(uid))
            gameObject.SetActive(false);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        CombatContext.Begin(enemyId, uid, SceneManager.GetActiveScene().name, other.transform.position);
        SceneManager.LoadScene(fightScene);
    }
}