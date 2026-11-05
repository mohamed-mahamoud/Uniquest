using UnityEngine;

public static class SfxSettings
{
    private const string Key = "SfxVolume";
    private const float DefaultVolume = 0.7f;

    private static float? current;

    // Dernière valeur enregistrée (survit à la fermeture du jeu)
    public static float Saved => PlayerPrefs.GetFloat(Key, DefaultVolume);

    // Valeur utilisée actuellement dans le jeu
    public static float Current => current ?? Saved;

    // Change le volume en direct, sans l'enregistrer
    public static void Preview(float value) => current = value;

    // Applique et enregistre définitivement (bouton SAVE)
    public static void Save(float value)
    {
        current = value;
        PlayerPrefs.SetFloat(Key, value);
        PlayerPrefs.Save();
    }

    // Revient à la dernière valeur enregistrée (bouton RETOUR)
    public static void ResetToSaved() => current = Saved;
}