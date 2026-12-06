using UnityEngine;

public class PlayerSpriteCapture : MonoBehaviour
{
    private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer == null)
            Debug.LogWarning("[PlayerSpriteCapture] Aucun SpriteRenderer trouvé sur le Player.");
    }

    private void LateUpdate()
    {
        if (spriteRenderer != null && spriteRenderer.sprite != null)
            CombatSprites.PlayerSprite = spriteRenderer.sprite;
    }
}