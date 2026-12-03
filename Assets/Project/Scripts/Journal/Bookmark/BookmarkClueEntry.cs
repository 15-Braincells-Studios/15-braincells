using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BookmarkClueEntryUI : MonoBehaviour
{
    public TMP_Text clueNameText;
    public Button button;
    public Button bookmarkButton;

    [Tooltip("Colour of the row while it is chosen as evidence for the accuse screen.")]
    public Color evidenceColor = new Color(0.85f, 0.72f, 0.52f, 1f);

    private ClueData clueData;
    private BookmarkClueListUI bookmarkListUI;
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

    public void Setup(ClueData clue, BookmarkClueListUI listUI)
    {
        clueData = clue;
        bookmarkListUI = listUI;

        bookmarkManager = FindFirstObjectByType<BookmarkManager>();

        clueNameText.text = clue.clueName;

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() =>
        {
            bookmarkListUI.ShowClue(clueData);
        });

        bookmarkButton.onClick.RemoveAllListeners();
        bookmarkButton.onClick.AddListener(() =>
        {
            bookmarkManager.ToggleClueBookmark(clueData);
        });

        UpdateBookmarkColor();
    }

    private void UpdateBookmarkColor()
    {
        Image buttonImage = bookmarkButton.GetComponent<Image>();

        bool isBookmarked = bookmarkManager.bookmarkedClues.Contains(clueData);

        buttonImage.color = isBookmarked ? Color.yellow : Color.black;
    }
}