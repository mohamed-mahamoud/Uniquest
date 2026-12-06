using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class CombatArena : MonoBehaviour
{
    [SerializeField] private Image enemyImage;
    [SerializeField] private Image playerImage;

    // Last sprites requested, re-applied one frame later in case something resets them
    private Sprite enemySprite;
    private Sprite playerSprite;

    public void SetEnemy(string enemyId)
    {
        enemySprite = GameData.GetEnemySprite(enemyId);
        ApplyEnemySprite();
    }

    public void SetEnemySprite(string spriteName)
    {
        enemySprite = GameData.GetEnemySpriteByName(spriteName);
        ApplyEnemySprite();
    }

    private void ApplyEnemySprite()
    {
        Show("Enemy", enemyImage, enemySprite);
        StartCoroutine(ReapplyNextFrame());
    }

    public void SetPlayer(Sprite sprite)
    {
        playerSprite = sprite;
        Show("Player", playerImage, playerSprite);
    }

    public void HideEnemy()
    {
        if (enemyImage != null)
            enemyImage.enabled = false;
    }

    // Applies the sprites again after one frame, then logs the final state
    private IEnumerator ReapplyNextFrame()
    {
        yield return null;
        Show("Enemy (retry)", enemyImage, enemySprite);
        Show("Player (retry)", playerImage, playerSprite);
    }

    // Applies a sprite and logs everything that could make the image invisible
    private static void Show(string label, Image image, Sprite sprite)
    {
        if (image == null)
        {
            Debug.LogWarning($"[Arena] {label}: image NOT ASSIGNED");
            return;
        }

        image.sprite = sprite;
        image.preserveAspect = true;
        image.color = Color.white;
        image.enabled = sprite != null;
        if (sprite != null && !image.gameObject.activeSelf)
            image.gameObject.SetActive(true);

        Rect r = image.rectTransform.rect;
        Debug.Log($"[Arena] {label}: sprite={(sprite == null ? "NULL" : sprite.name)}, " +
                  $"enabled={image.enabled}, active={image.gameObject.activeInHierarchy}, " +
                  $"size={r.width}x{r.height}, alpha={image.color.a}");
    }
}