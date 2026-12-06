using UnityEngine;
using UnityEngine.SceneManagement;

public class RandomSkeletonEncounter : MonoBehaviour
{
    private const string SkeletonEnemyId = "1";

    [Header("Scenes")]
    [SerializeField] private string gameplaySceneName = "Game";
    [SerializeField] private string fightSceneName = "Scenes/Fight/Fight";

    [Header("Player")]
    [SerializeField] private Transform player;

    [Header("Encounter frequency")]
    [SerializeField, Min(0.1f)] private float minDistanceBetweenChecks = 5f;
    [SerializeField, Min(0.1f)] private float maxDistanceBetweenChecks = 10f;
    [SerializeField, Range(0f, 1f)] private float encounterChancePerCheck = 0.25f;

    private Vector3 previousPosition;
    private float distanceSinceCheck;
    private float nextCheckDistance;
    private bool hasPreviousPosition;
    private bool encounterStarted;
    private bool warnedAboutMissingPlayer;

    private void Awake()
    {
        nextCheckDistance = RollNextCheckDistance();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void Update()
    {
        if (SceneManager.GetActiveScene().name != gameplaySceneName)
        {
            hasPreviousPosition = false;
            return;
        }

        if (!TryResolvePlayer())
        {
            hasPreviousPosition = false;
            return;
        }

        Vector3 currentPosition = player.position;
        if (!hasPreviousPosition)
        {
            previousPosition = currentPosition;
            hasPreviousPosition = true;
            return;
        }

        distanceSinceCheck += Vector2.Distance(previousPosition, currentPosition);
        previousPosition = currentPosition;

        while (!encounterStarted && distanceSinceCheck >= nextCheckDistance)
        {
            distanceSinceCheck -= nextCheckDistance;
            if (Random.value < encounterChancePerCheck)
            {
                StartRandomFight(currentPosition);
                return;
            }

            nextCheckDistance = RollNextCheckDistance();
        }
    }

    private bool TryResolvePlayer()
    {
        if (PersistentPlayer.Instance != null)
            player = PersistentPlayer.Instance.transform;

        if (player == null)
        {
            PlayerController2D playerController = FindFirstObjectByType<PlayerController2D>();
            if (playerController != null)
                player = playerController.transform;
        }

        if (player == null)
        {
            if (!warnedAboutMissingPlayer)
            {
                Debug.LogWarning("RandomSkeletonEncounter: player Transform is not available yet.", this);
                warnedAboutMissingPlayer = true;
            }

            return false;
        }

        warnedAboutMissingPlayer = false;
        return true;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != gameplaySceneName)
            return;

        encounterStarted = false;
        distanceSinceCheck = 0f;
        nextCheckDistance = RollNextCheckDistance();
        hasPreviousPosition = false;
    }

    private float RollNextCheckDistance()
    {
        float minimum = Mathf.Max(0.1f, minDistanceBetweenChecks);
        float maximum = Mathf.Max(minimum, maxDistanceBetweenChecks);
        return Random.Range(minimum, maximum);
    }

    private void StartRandomFight(Vector3 playerPosition)
    {
        encounterStarted = true;
        CombatContext.Begin(
            SkeletonEnemyId,
            null,
            SceneManager.GetActiveScene().name,
            playerPosition);

        FadeTransition.LoadScene(fightSceneName);
    }
}
