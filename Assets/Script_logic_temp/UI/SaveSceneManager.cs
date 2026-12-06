using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class SaveSceneManager : MonoBehaviour
{
    [SerializeField] private SaveSlotUI[] slots;
    [SerializeField] private Button backButton;
    [SerializeField] private string menuScene = "MainMenu";

    private void Start()
    {
        foreach (var slot in slots)
        {
            slot.Selected += OnSelected;
            slot.DoubleClicked += OnDoubleClicked;
            RefreshSlot(slot);
        }

        backButton.onClick.AddListener(() => SceneManager.LoadScene(menuScene));
    }

    private void OnDestroy()
    {
        foreach (var slot in slots)
        {
            if (slot == null) continue;
            slot.Selected -= OnSelected;
            slot.DoubleClicked -= OnDoubleClicked;
        }
    }

    private void RefreshSlot(SaveSlotUI slot)
    {
        SaveData data = SaveSystem.Read(slot.Index);

        if (data == null)
            slot.Refresh(false, "", "", 0f);
        else
            slot.Refresh(true, data.sceneName, data.saveDate, data.playTimeSeconds);
    }

    private void OnSelected(SaveSlotUI slot)
    {
        SaveSlotSelection.Select(slot.Index);
    }

    private void OnDoubleClicked(SaveSlotUI slot)
    {
        if (!slot.HasSave) return;

        SaveSlotSelection.Select(slot.Index);
        SaveSystem.LoadGame(slot.Index);
    }
}