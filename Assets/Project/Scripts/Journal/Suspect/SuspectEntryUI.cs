using Project.Scripts.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System;
using UnityEngine.EventSystems;

public class SuspectEntryUI : MonoBehaviour
{
    [SerializeField] private Button entryButton;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text occupationText;
    [SerializeField] private Image portraitImage;
    private string characterId;
    private Sprite portrait;
    private Color emptyPortraitColor;
    public string CharacterId => characterId;
    
    public void Setup(SuspectData suspect, Sprite portrait, Action<SuspectData> onSelected)
    {
        characterId = suspect.character_id;
        this.portrait = portrait;
        if (portraitImage != null)
            emptyPortraitColor = portraitImage.color;
        Refresh(suspect);

        entryButton.onClick.RemoveAllListeners();
        entryButton.onClick.AddListener(() => onSelected?.Invoke(suspect));
    }
    public void Refresh(SuspectData suspect)
    {
        nameText.text = suspect.has_been_met ? suspect.name : "????";
        occupationText.text = suspect.has_been_met ? suspect.occupation : "";

        // The picture shows up together with the name: only once the player has talked to them
        if (portraitImage != null)
        {
            bool show = suspect.has_been_met && portrait != null;
            portraitImage.sprite = show ? portrait : null;
            portraitImage.color = show ? Color.white : emptyPortraitColor;
            portraitImage.preserveAspect = true;
        }
    }
    
}
