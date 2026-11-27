using TMPro;
using UnityEngine;

// Put this on a text inside a DocumentView. When the document is shown, the template is filled in for the clue.
//
// Placeholders you can use:
//   {writing}        the words written on it: "All experiments in the infirmary are forbidden. If caught, ..."
//   {writing_first}  only the first sentence: "All experiments in the infirmary are forbidden."
//   {writing_rest}   everything after the first sentence: "If caught, the Doctor will be banished."
//   {description}    what it is: "Royal decree signed by the King"
//   {text}           the whole clue text
//   {room}           where it lies: "the infirmary"
//   the clue's own values, like {victim} "the King" or {suspect} "the Doctor",
//   and {victim_name} / {suspect_name} for the plain name: "King", "Doctor",
//   {victim_fullname} for their own name from the character list: "Reynold Valmont",
//   {victim_majesty} for "His Majesty" or "Her Majesty".
//   So "{victim_majesty}, {victim_name} {victim_fullname}" gives "His Majesty, King Reynold Valmont".
// A placeholder the clue doesn't have stays visible in the text, so a typo shows up when you test.
[RequireComponent(typeof(TMP_Text))]
public class DocumentField : MonoBehaviour
{
    [TextArea(1, 4)]
    [Tooltip("Text with placeholders, like: Issued by {victim}")]
    public string template = "";

    TMP_Text text;

    public TMP_Text Text => text != null ? text : text = GetComponent<TMP_Text>();

    // start from what the text already says, so you only have to swap the [generated] part
    void Reset()
    {
        template = GetComponent<TMP_Text>().text;
    }
}
