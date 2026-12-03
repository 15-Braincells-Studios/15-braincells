using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One row in the accuse screen's evidence list: a clue chosen in the journal,
// or the "{ Select evidence }" placeholder. Clicking it opens the journal.
public class EvidenceEntryUI : MonoBehaviour
{
    public TMP_Text label;
    public Button button;
    public Image background;
    [Tooltip("The line under the row; hidden in review mode.")]
    public GameObject divider;

    public Color normalColor = new Color(1f, 1f, 1f, 0f);                // see-through
    public Color selectedColor = new Color(0.55f, 0.40f, 0.20f, 0.25f);  // light brown

    private ClueData clue;

    // Null for the placeholder row
    public ClueData Clue => clue;

    public void Setup(ClueData clueData, System.Action onClick)
    {
        clue = clueData;

        label.text = string.IsNullOrEmpty(clue.description)
            ? clue.clueName
            : clue.clueName + ": " + clue.description;

        SetClick(onClick);
    }

    // The row shown while no evidence is chosen yet
    public void SetupPlaceholder(string text, System.Action onClick)
    {
        clue = null;
        label.text = text;
        SetClick(onClick);
    }

    private void SetClick(System.Action onClick)
    {
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => onClick?.Invoke());
        SetSelected(false);
    }

    public void SetSelected(bool selected)
    {
        if (background != null)
            background.color = selected ? selectedColor : normalColor;
    }

    // Review mode after signing: the row becomes a written line that can't be clicked.
    // The label copies font, style and colour from styleSource so it matches the written answers.
    public void Lock(TMP_Text styleSource, float fontSize)
    {
        button.enabled = false;
        SetSelected(false);

        if (divider != null)
            divider.SetActive(false);

        if (styleSource != null)
        {
            label.font = styleSource.font;
            label.fontSharedMaterial = styleSource.fontSharedMaterial;
            label.fontStyle = styleSource.fontStyle;
            label.color = styleSource.color;
        }

        if (fontSize > 0f)
            label.fontSize = fontSize;

        // Without the underline the rows can sit closer together, like lines of writing
        VerticalLayoutGroup layout = GetComponent<VerticalLayoutGroup>();
        if (layout != null)
            layout.padding = new RectOffset(layout.padding.left, layout.padding.right, 2, 2);
    }

    // Colours the line green or red after signing. Wrong lines are also struck through,
    // so the difference doesn't depend on colour alone.
    public void MarkResult(bool correct, Color color)
    {
        label.color = color;
        if (!correct)
            label.fontStyle |= FontStyles.Strikethrough;
    }

    // Cuts the label off after maxLines lines and ends it with "...".
    // Call after the layout has been rebuilt, so the label already has its final width.
    public void LimitLines(int maxLines)
    {
        if (maxLines <= 0) return;

        label.overflowMode = TextOverflowModes.Ellipsis;
        label.ForceMeshUpdate();

        TMP_TextInfo info = label.textInfo;
        if (info.lineCount <= maxLines) return;

        // Height of exactly maxLines lines. The layout group uses this instead of the full text height,
        // and TextMeshPro replaces whatever doesn't fit with "..."
        float height = info.lineInfo[0].ascender - info.lineInfo[maxLines - 1].descender + 1f;

        LayoutElement element = label.GetComponent<LayoutElement>();
        if (element == null)
            element = label.gameObject.AddComponent<LayoutElement>();
        element.preferredHeight = height;
    }
}