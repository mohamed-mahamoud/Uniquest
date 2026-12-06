using UnityEngine;

public class BossDoor : MonoBehaviour
{
    [SerializeField] private GameObject boss1;
    [SerializeField] private GameObject boss2;

    private void Update()
    {
        if (IsDead(boss1) && IsDead(boss2))
        {
            gameObject.SetActive(false);
        }
    }

    private bool IsDead(GameObject boss)
    {
        return boss == null || !boss.activeInHierarchy;
    }
}