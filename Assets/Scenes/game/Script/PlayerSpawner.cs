using UnityEngine;

public class PlayerSpawner : MonoBehaviour
{
    // Empty object placed on the tilemap where the player should appear
    [Tooltip("Objet vide placé sur la tilemap là où le joueur doit apparaître")]
    [SerializeField] private Transform spawnPoint;

    private void Start()
    {
        // Coming back from a fight: put the player where the fight started
        if (CombatContext.TryConsumeReturnPosition(out Vector3 returnPos))
        {
            returnPos.z = 0f;
            transform.position = returnPos;
            return;
        }

        // Normal entry: use the spawn point
        if (spawnPoint == null)
        {
            Debug.LogWarning("PlayerSpawner : aucun spawnPoint assigné !", this);
            return;
        }

        Vector3 pos = spawnPoint.position;
        pos.z = 0f;
        transform.position = pos;
    }
}