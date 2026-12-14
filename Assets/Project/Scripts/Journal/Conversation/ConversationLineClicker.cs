using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

// Sits on a conversation text in the journal (the Conversations page and the Bookmarks page).
// While the accuse screen is open each line is a <link>; clicking one reports which line it was.
public class ConversationLineClicker : MonoBehaviour, IPointerClickHandler
{
    private TMP_Text text;
    private Action<int> onLineClicked;

    // Adds the clicker to the text (once) and tells it what to do with a clicked line
    public static ConversationLineClicker Attach(TMP_Text conversationText, Action<int> lineClicked)
    {
        if (conversationText == null) return null;

        ConversationLineClicker clicker = conversationText.GetComponent<ConversationLineClicker>();
        if (clicker == null)
            clicker = conversationText.gameObject.AddComponent<ConversationLineClicker>();

        clicker.text = conversationText;
        clicker.onLineClicked = lineClicked;

        // Without this the click goes through the text to whatever is behind it and no line is ever clicked.
        // Set here, not only in the prefab, so a prefab change can't silently break it again.
        conversationText.raycastTarget = true;

        return clicker;
    }

    // The text may have changed while the page was hidden
    private void OnEnable() => FitClickAreaToText();

    public void OnPointerClick(PointerEventData eventData)
    {
        if (text == null || onLineClicked == null) return;

        int linkIndex = TMP_TextUtilities.FindIntersectingLink(text, eventData.position, eventData.pressEventCamera);
        if (linkIndex < 0) return;

        if (int.TryParse(text.textInfo.linkInfo[linkIndex].GetLinkID(), out int lineIndex))
            onLineClicked(lineIndex);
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
