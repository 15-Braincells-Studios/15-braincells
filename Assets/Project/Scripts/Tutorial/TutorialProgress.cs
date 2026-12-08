using System.Collections.Generic;
using UnityEngine;

// Remembers which tutorials the player has already seen, across play sessions (PlayerPrefs).
// Static, so the "Reset tutorials" button also works in the main menu where there is no TutorialManager.
public static class TutorialProgress
{
    private const string Key = "tutorials_seen";
    private const char Separator = '|';

    private static HashSet<string> seen;

    private static HashSet<string> Seen
    {
        get
        {
            if (seen == null)
            {
                seen = new HashSet<string>();
                foreach (string id in PlayerPrefs.GetString(Key, "").Split(Separator))
                    if (id.Length > 0) seen.Add(id);
            }
            return seen;
        }
    }

    public static bool HasSeen(string id) => Seen.Contains(id);

    public static void MarkSeen(string id)
    {
        if (!Seen.Add(id)) return;
        PlayerPrefs.SetString(Key, string.Join(Separator.ToString(), Seen));
        PlayerPrefs.Save();
    }

    public static void ResetAll()
    {
        Seen.Clear();
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
    }
}
