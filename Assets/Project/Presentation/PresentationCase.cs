using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Project.Scripts.NPC;
using UnityEngine;

// DEMO ONLY: plays a hand-written case for the presentation video, from presentation_case.json.
// While this component is enabled in the scene:
// - only the characters in the JSON can be talked to; every other NPC is hidden
// - those characters say only their lines from the JSON (no generated lines)
// - the suspects tab only shows those characters
// - no generated clue objects are placed in the level
// - "startEvidence" is in the journal from the start, and "items" become evidence when picked up
// Remove this component (or the whole Presentation folder) and the game works as before.
[DefaultExecutionOrder(-90)]
public class PresentationCase : MonoBehaviour
{
    [Serializable]
    public class CharacterLines
    {
        public string characterId = "";
        public List<string> lines = new List<string>();
    }

    [Serializable]
    public class Entry
    {
        public string id = "";
        public string name = "";
        public string description = "";
    }

    [Serializable]
    private class Data
    {
        public List<CharacterLines> characters = new List<CharacterLines>();
        public List<Entry> startEvidence = new List<Entry>();
        public List<Entry> items = new List<Entry>();
    }

    [Serializable]
    public class EvidenceImage
    {
        [Tooltip("The id of a startEvidence entry in the JSON.")]
        public string id = "";
        [Tooltip("Picture in the journal. Make one with right-click on a model > Create Item Icon.")]
        public Sprite image;
    }

    [Tooltip("presentation_case.json in the Presentation folder.")]
    [SerializeField] private TextAsset caseJson;

    [Tooltip("Pictures for the start evidence (a JSON file can't hold a sprite). Evidence without one has no picture.")]
    [SerializeField] private List<EvidenceImage> evidenceImages = new List<EvidenceImage>
    {
        new EvidenceImage { id = "presentation_suspicious_wine_bottle" }
    };

    [Tooltip("Optional: the journal's ClueManager. Empty: found in the scene.")]
    [SerializeField] private ClueManager clueManager;

    // The presentation case of this scene, or null when there is none (the normal game).
    public static PresentationCase Active { get; private set; }

    private Data data = new Data();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Active = null;

    private void Awake()
    {
        if (caseJson == null)
        {
            Debug.LogError("PresentationCase: assign presentation_case.json. The normal game is played instead.", this);
            return;
        }

        data = JsonUtility.FromJson<Data>(caseJson.text) ?? new Data();
        Active = this;

        // Hide every NPC that is not part of the presentation
        foreach (Dialog dialog in FindObjectsByType<Dialog>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!IsInCase(dialog.CharacterId))
                dialog.gameObject.SetActive(false);
        }
    }

    private IEnumerator Start()
    {
        if (Active != this)
            yield break;

        // Wait a frame, so the journal and its notifications have finished setting up
        yield return null;

        if (clueManager == null)
            clueManager = FindFirstObjectByType<ClueManager>(FindObjectsInactive.Include);

        if (clueManager == null)
        {
            Debug.LogWarning("PresentationCase: no ClueManager in the scene, so the start evidence is not added.", this);
            yield break;
        }

        foreach (Entry evidence in data.startEvidence)
        {
            clueManager.AddClue(new ClueData
            {
                clueID = evidence.id,
                clueName = evidence.name,
                description = evidence.description,
                clueImage = evidenceImages.FirstOrDefault(i => i.id == evidence.id)?.image,
                clueType = "Item"
            });
        }
    }

    private void OnDestroy()
    {
        if (Active == this)
            Active = null;
    }

    public bool IsInCase(string characterId) =>
        data.characters.Any(c => c.characterId == characterId);

    // The lines this character says in the presentation. Empty when they are not in it.
    public IReadOnlyList<string> GetLines(string characterId) =>
        data.characters.FirstOrDefault(c => c.characterId == characterId)?.lines ?? new List<string>();

    // A pickup item from the JSON, like the toxin vial.
    public bool TryGetItem(string itemId, out Entry item)
    {
        item = data.items.FirstOrDefault(i => i.id == itemId);
        return item != null;
    }
}
