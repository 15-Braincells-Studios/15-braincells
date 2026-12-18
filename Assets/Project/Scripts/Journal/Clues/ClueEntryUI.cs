using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
public class ClueEntryUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    public TMP_Text clueNameText;
    public Button button;

    public Button bookmarkButton;

    [Tooltip("Colour of the row while it is chosen as evidence for the accuse screen.")]
    public Color evidenceColor = new Color(0.85f, 0.72f, 0.52f, 1f);

    private ClueData clueData;
    private ClueListUI clueListUI;
    private BookmarkManager bookmarkManager;

    private Image rowImage;
    private Color normalColor;

    public ClueData Clue => clueData;

    // Tints the row while this clue is chosen as evidence
    public void SetEvidenceMark(bool marked)
    {
        if (rowImage == null)
        {
            rowImage = GetComponent<Image>();
            if (rowImage == null) return;
            normalColor = rowImage.color;
        }

        rowImage.color = marked ? evidenceColor : normalColor;
    }

    // Initializes this clue entry
    public void Setup(ClueData clue, ClueListUI listUI)
    {
        clueData = clue;
        clueListUI = listUI;

        clueNameText.text = clue.clueName;

        bookmarkManager = FindFirstObjectByType<BookmarkManager>();

        // Display clue details when clicked
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() =>
        {
            clueListUI.ShowClue(clueData);
        });

        // Update bookmark button
        UpdateBookmarkColor();

        bookmarkButton.onClick.RemoveAllListeners();
        bookmarkButton.onClick.AddListener(() =>
        {
            bookmarkManager.ToggleClueBookmark(clueData);
            UpdateBookmarkColor();
        });
    }
    private void OnEnable()
    {
        if (clueData != null && bookmarkManager != null)
        {
            UpdateBookmarkColor();
        }
    }

    // Updates the bookmark button color
    private void UpdateBookmarkColor()
    {
        // No BookmarkManager in this scene: hide the bookmark button instead of crashing
        if (bookmarkManager == null)
        {
            bookmarkButton.gameObject.SetActive(false);
            return;
        }

        bool isBookmarked = bookmarkManager.bookmarkedClues.Contains(clueData);

        Image buttonImage = bookmarkButton.GetComponent<Image>();
        buttonImage.color = isBookmarked ? Color.yellow : Color.white;
    }
    public void OnPointerEnter(PointerEventData eventData)
    {
        SetRowAlpha(1f);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        SetRowAlpha(0f);
    }
    public void OnSelect(BaseEventData eventData)
    {
        SetRowAlpha(1f);
    }

    public void OnDeselect(BaseEventData eventData)
    {
        SetRowAlpha(0f);
    }

    private void SetRowAlpha(float alpha)
    {
        if (button == null)
            button = GetComponent<Button>();

        if (button == null) return;

        Image buttonImage = button.targetGraphic as Image;
        if (buttonImage == null) return;

        Color color = buttonImage.color;
        color.a = alpha;
        buttonImage.color = color;
    }
}