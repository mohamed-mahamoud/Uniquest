using System.Collections.Generic;
using UnityEngine;

public static class CombatSprites
{
    private const string FallbackCharacterId = "brun";
    public static Sprite PlayerSprite;

    private static readonly Dictionary<string, Sprite> characterSprites =
        new Dictionary<string, Sprite>();

    public static void RegisterCharacterSprite(string characterId, Sprite sprite)
    {
        if (string.IsNullOrWhiteSpace(characterId) || sprite == null)
            return;

        characterSprites[characterId] = sprite;
    }

    public static Sprite GetCharacterSprite(string characterId)
    {
        if (string.IsNullOrWhiteSpace(characterId))
            return null;

        if (characterSprites.TryGetValue(characterId, out Sprite sprite))
            return sprite;

        characterSprites.TryGetValue(FallbackCharacterId, out sprite);
        return sprite;
    }
}