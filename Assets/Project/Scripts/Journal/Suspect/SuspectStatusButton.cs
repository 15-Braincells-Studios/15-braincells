using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SuspectStatusButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    // Which question this button answers. The accuse screen fills its target/culprit
    // from the one suspect whose button is on the check mark.
    public enum Role { None, Culprit, Target }

    [SerializeField] private Image statusImage;
    [SerializeField] private Button button;
    [Tooltip("Culprit for the perpetrator column, Target for the victim column. None is ignored by the accuse screen.")]
    [SerializeField] private Role role = Role.None;

    // The sprites are shown in this order: question mark, cross, check mark.
    // (The field names are older than that meaning, kept so the prefab references stay.)
    [Header("Status Sprites")]
    [SerializeField] private Sprite unknownSprite;
    [SerializeField] private Sprite victimSprite;
    [SerializeField] private Sprite perpetratorSprite;

    private const int CheckedStatus = 2;

    private Sprite[] statusSprites;
    private int currentStatus = 0;

    public Role MarkRole => role;

    // True when the player put a check mark here
    public bool IsChecked => currentStatus == CheckedStatus;

    private void Awake()
    {
        statusSprites = new Sprite[]
        {
            unknownSprite,
            victimSprite,
            perpetratorSprite
        };

        button.onClick.AddListener(ChangeStatus);
        UpdateStatus();
    }

    private void ChangeStatus()
    {
        currentStatus = (currentStatus + 1) % statusSprites.Length;
        UpdateStatus();
    }

    private void UpdateStatus()
    {
        statusImage.sprite = statusSprites[currentStatus];
    }
    public void OnPointerEnter(PointerEventData eventData)
    {
        SetAlpha(1f);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        SetAlpha(0f);
    }
    public void OnSelect(BaseEventData eventData)
    {
        SetAlpha(1f);
    }

    public void OnDeselect(BaseEventData eventData)
    {
        SetAlpha(0f);
    }

    private void SetAlpha(float alpha)
    {
        Image buttonImage = button.targetGraphic as Image;
        if (buttonImage == null) return;

        Color color = buttonImage.color;
        color.a = alpha;
        buttonImage.color = color;
    }
}
