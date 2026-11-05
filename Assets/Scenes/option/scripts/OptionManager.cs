using UnityEngine;
using UnityEngine.UI;

public class OptionManager : MonoBehaviour
{
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private string menuScene = "MainMenu";
    [SerializeField] private string continueScene = "game"; 

    private float musicPending;
    private float sfxPending;

    private void Start()
    {
        musicPending = MusicPlayer.Instance != null ? MusicPlayer.Instance.Volume : MusicPlayer.SavedVolume;
        musicSlider.minValue = 0f;
        musicSlider.maxValue = 1f;
        musicSlider.SetValueWithoutNotify(musicPending);
        musicSlider.onValueChanged.AddListener(OnMusicChanged);

        if (sfxSlider != null)
        {
            sfxPending = SfxSettings.Current;
            sfxSlider.minValue = 0f;
            sfxSlider.maxValue = 1f;
            sfxSlider.SetValueWithoutNotify(sfxPending);
            sfxSlider.onValueChanged.AddListener(OnSfxChanged);
        }
    }

    private void OnMusicChanged(float value)
    {
        musicPending = value;
        if (MusicPlayer.Instance != null) MusicPlayer.Instance.Preview(value);
    }

    private void OnSfxChanged(float value)
    {
        sfxPending = value;
        SfxSettings.Preview(value);
    }

    // Bouton SAVE : enregistre définitivement (survit à la fermeture du jeu)
    public void Save()
    {
        if (MusicPlayer.Instance != null) MusicPlayer.Instance.Save(musicPending);
        if (sfxSlider != null) SfxSettings.Save(sfxPending);
    }

    // Bouton CONTINUER : garde les réglages dans tout le jeu et quitte les options
    public void Continue()
    {
        if (MusicPlayer.Instance != null) MusicPlayer.Instance.Preview(musicPending);
        SfxSettings.Preview(sfxPending);
        SceneLoader.Load(continueScene);
    }

    // Bouton RETOUR : annule ce qui n'a pas été sauvegardé et retourne au MainMenu
    public void Back()
    {
        if (MusicPlayer.Instance != null) MusicPlayer.Instance.ResetToSaved();
        SfxSettings.ResetToSaved();
        SceneLoader.Load(menuScene);
    }
}