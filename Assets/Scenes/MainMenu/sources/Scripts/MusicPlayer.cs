using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class MusicPlayer : MonoBehaviour
{
    private const string VolumeKey = "MusicVolume";
    private const float DefaultVolume = 0.7f;

    public static MusicPlayer Instance { get; private set; }
    public static float SavedVolume => PlayerPrefs.GetFloat(VolumeKey, DefaultVolume);

    private AudioSource audioSource;

    // Volume actuel de la musique (utilisé par OptionManager)
    public float Volume => audioSource.volume;

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        audioSource = GetComponent<AudioSource>();
        audioSource.loop = true;
        audioSource.volume = SavedVolume;
        if (!audioSource.isPlaying) audioSource.Play();
    }

    // Change le volume en direct, sans l'enregistrer
    public void Preview(float value) => audioSource.volume = value;

    // Applique et enregistre définitivement (bouton SAVE)
    public void Save(float value)
    {
        audioSource.volume = value;
        PlayerPrefs.SetFloat(VolumeKey, value);
        PlayerPrefs.Save();
    }

    // Revient à la dernière valeur enregistrée (bouton RETOUR)
    public void ResetToSaved() => audioSource.volume = SavedVolume;
}