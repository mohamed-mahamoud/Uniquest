using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class SaveSlotUI : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private int index;
    [SerializeField] private TMP_Text texteNom;
    [SerializeField] private TMP_Text texteDate;
    [SerializeField] private TMP_Text texteTempsJeu;

    public int Index => index;
    public bool HasSave { get; private set; }

    public event Action<SaveSlotUI> Selected;
    public event Action<SaveSlotUI> DoubleClicked;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.clickCount >= 2) DoubleClicked?.Invoke(this);
        else Selected?.Invoke(this);
    }

    public void Refresh(bool exists, string playerName, string date, float playTimeSeconds)
{
    HasSave = exists;
    Debug.Log($"[SlotUI] Slot {index}: exists={exists}, nom={texteNom?.name}, date={texteDate?.name}, temps={texteTempsJeu?.name}");

    if (!exists)
    {
        texteNom.text = "Emplacement vide";
        texteDate.text = "";
        texteTempsJeu.text = "";
        return;
    }

    var t = TimeSpan.FromSeconds(playTimeSeconds);
    texteNom.text = playerName;
    texteDate.text = date;
    texteTempsJeu.text = $"{(int)t.TotalHours}h{t.Minutes:00}";
}
}