using System.Collections.Generic;
using UnityEngine;

// Sits on the TutorialCanvas prefab. Shows tutorial popups one at a time in the top-left corner.
// Tutorials that were already seen, are on screen, or are already waiting are skipped.
public class TutorialManager : MonoBehaviour
{
    public static TutorialManager Instance { get; private set; }

    [SerializeField] private Transform popupParent;
    [SerializeField] private TutorialPopup popupPrefab;

    [Tooltip("Shown after the player finishes their first conversation with any NPC.")]
    [SerializeField] private TutorialData afterConversationTutorial;

    private readonly Queue<TutorialData> queue = new Queue<TutorialData>();
    private TutorialData current;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // Static so callers don't need a reference. Does nothing in scenes without a TutorialCanvas.
    public static void Show(TutorialData tutorial)
    {
        if (Instance != null) Instance.Enqueue(tutorial);
    }

    // Called by Dialog when a conversation ends, so the tutorial only has to be assigned here
    // instead of on every NPC.
    public static void ShowAfterConversation()
    {
        if (Instance != null) Instance.Enqueue(Instance.afterConversationTutorial);
    }

    private void Enqueue(TutorialData tutorial)
    {
        if (tutorial == null) return;
        if (TutorialProgress.HasSeen(tutorial.Id) || tutorial == current || queue.Contains(tutorial)) return;

        queue.Enqueue(tutorial);
        if (current == null) ShowNext();
    }

    private void ShowNext()
    {
        current = null;
        if (queue.Count == 0) return;

        current = queue.Dequeue();

        // Marked as seen once it is actually shown, so quitting with tutorials still queued
        // shows those next time.
        TutorialProgress.MarkSeen(current.Id);

        TutorialPopup popup = Instantiate(popupPrefab, popupParent);
        popup.Show(current, ShowNext);
    }

    [ContextMenu("Reset tutorials")]
    private void ResetTutorials()
    {
        TutorialProgress.ResetAll();
    }
}
