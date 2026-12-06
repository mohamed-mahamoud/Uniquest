using UnityEngine;

public class MainMenuManager : MonoBehaviour
{
    [Header("Exact scene names (see Build Profiles)")]
    [SerializeField] private string loadingScene = "loadScene";
    [SerializeField] private string gameScene = "Game";
    [SerializeField] private string optionsScene = "Options";
    [SerializeField] private string saveScene = "sauvegarde";

    public void Play()
    {
        SaveSystem.NewGame();   // clears Pending: no save is loaded
        GameSeed.NewGame();     // new drop seed for this run
        Debug.Log($"[Seed] New game, DropSeed = {GameSeed.DropSeed}");

        SceneLoader.LoadWithLoadingScreen(loadingScene, gameScene);
    }

    public void Options() => SceneLoader.Load(optionsScene);

    public void LoadOrSave() => SceneLoader.Load(saveScene);

    public void Quit() => GameQuitter.Quit();
}