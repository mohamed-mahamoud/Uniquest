using UnityEngine;
using UnityEngine.InputSystem;

public class GameMenu : MonoBehaviour
{
    [SerializeField] private GameObject pauseMenu;
    [SerializeField] private bool pauseGameWhenOpen = true;

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Toggle();
        }
    }

    public void Toggle()
    {
        bool open = !pauseMenu.activeSelf;
        pauseMenu.SetActive(open);

        if (pauseGameWhenOpen)
            Time.timeScale = open ? 0f : 1f;
    }

    public void Save()
    {
        SaveManager manager = FindFirstObjectByType<SaveManager>();
        if (manager == null)
        {
            Debug.LogError("Aucun SaveManager dans la scène courante.");
            return;
        }

        manager.SaveAuto(); // the SaveManager picks the slot
    }

    public void Quit()
    {
        Time.timeScale = 1f;
        GameQuitter.Quit();
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        SceneLoader.LoadWithLoadingScreen("Scenes/load/loadScene", "Scenes/MainMenu/MainMenu");
    }
}