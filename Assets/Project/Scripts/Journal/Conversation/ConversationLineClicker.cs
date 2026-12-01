using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

// Sits on the journal's conversation text (added by ConversationListUI).
// While the accuse screen is open each line is a <link>; clicking one tells the list which line it was.
public class ConversationLineClicker : MonoBehaviour, IPointerClickHandler
{
    private ConversationListUI list;
    private TMP_Text text;

    public void Setup(ConversationListUI conversationList, TMP_Text conversationText)
    {
        list = conversationList;
        text = conversationText;
    }

    // The text may have changed while the page was hidden
    private void OnEnable() => FitClickAreaToText();

    public void OnPointerClick(PointerEventData eventData)
    {
        if (list == null || text == null) return;

        int linkIndex = TMP_TextUtilities.FindIntersectingLink(text, eventData.position, eventData.pressEventCamera);
        if (linkIndex < 0) return;

        if (int.TryParse(text.textInfo.linkInfo[linkIndex].GetLinkID(), out int lineIndex))
            list.ClickLine(lineIndex);
    }

    // The text box is smaller than the text that overflows it, and only the box catches clicks.
    // Grow the clickable area (raycast padding, negative = bigger) so it covers all of the text.
    public void FitClickAreaToText()
    {
        if (text == null) return;

        text.ForceMeshUpdate();
        Bounds bounds = text.textBounds;
        Rect rect = text.rectTransform.rect;

        text.raycastPadding = new Vector4(
            Mathf.Min(0f, bounds.min.x - rect.xMin),
            Mathf.Min(0f, bounds.min.y - rect.yMin),
            Mathf.Min(0f, rect.xMax - bounds.max.x),
            Mathf.Min(0f, rect.yMax - bounds.max.y));
    }
}
