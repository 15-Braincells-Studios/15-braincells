using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using FifteenBraincells.MurderGenerator.Output;
using Project.Scripts.Core;
using UnityEngine;

// A full-screen layout for one kind of document, like a royal decree.
// While the player inspects a GeneratedNote whose Document View matches this View Id,
// this panel is shown instead of the 3D view, with every DocumentField filled in for that clue.
public class DocumentView : MonoBehaviour
{
    [Tooltip("Name a GeneratedNote uses to pick this layout, like RoyalDecree")]
    public string viewId = "RoyalDecree";

    // the end of the first sentence: . ! or ? followed by a space
    static readonly Regex FirstSentenceEnd = new Regex(@"(?<=[.!?])\s+");

    public void Show(GeneratedNote note)
    {
        CaseManager cases = CaseManager.Instance;
        if (cases == null || note.Clue == null)
            return;

        string[] sentences = FirstSentenceEnd.Split(note.Writing, 2);

        var extra = new Dictionary<string, string>
        {
            ["writing"] = note.Writing,
            ["writing_first"] = sentences[0],
            ["writing_rest"] = sentences.Length > 1 ? sentences[1] : "",
            ["description"] = note.Description,
            ["text"] = note.NoteText,
            ["room"] = cases.RenderRoom(note.Clue.Room),
        };

        // for every character in the clue, like {victim}:
        //   {victim_fullname}  their own name from the game's character list: "Reynold Valmont"
        //   {victim_majesty}   "His Majesty" or "Her Majesty", for a royal signature
        foreach (var arg in note.Clue.Args)
        {
            if (arg.Value is not CharacterArg character)
                continue;

            SuspectData profile = Array.Find(Localization.Suspects, s => s.character_id == character.Character.Id);
            extra[arg.Key + "_fullname"] = profile != null && !string.IsNullOrEmpty(profile.name)
                ? profile.name
                : cases.GetDisplayName(character.Character.Id);
            extra[arg.Key + "_majesty"] = character.Character.Sex == "Female" ? "Her Majesty" : "His Majesty";
        }

        foreach (DocumentField field in GetComponentsInChildren<DocumentField>(true))
            field.Text.text = cases.RenderTemplate(field.template, note.Clue, extra);

        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
