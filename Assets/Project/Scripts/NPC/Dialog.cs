using GenClue = FifteenBraincells.MurderGenerator.Output.Clue;
using System;
using Unity.VisualScripting;
using UnityEngine;
using TMPro;
using System.Collections;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using Project.Scripts.Core;
using Unity.Cinemachine;


namespace Project.Scripts.NPC
{
    public class Dialog : MonoBehaviour
    {
        [Header("Camera")]
        [SerializeField] private CinemachineCamera dialogueCamera; // CinemachineVirtualCamera in older versions
        [SerializeField] private int activePriority = 20;
        [SerializeField] private int inactivePriority = 0;
        
        [Header("Connect DialogID to the correct json name")]
        [SerializeField] private string dialogId = "guard_1";
        private readonly List<string> _lines = new();
        private readonly List<string> _lineKeys = new();
        private readonly List<string> _groups = new();
        
        [Header("Generator character id, like chef or king")]
        [SerializeField] private string characterId = "";
        public string CharacterId => characterId;
        
        [Header("Interaction")]
        [SerializeField] private float interactDistance = 4f;
        [SerializeField] private float lookRadius = 0.8f;
        
        // For every line: the generator clue it came from, or null for a fixed line from the JSON.
        private readonly List<GenClue> clues = new();
        // Generated clues this NPC has already put in the journal, so talking twice doesn't add them twice.
        private readonly HashSet<GenClue> addedToJournal = new();
        
        [SerializeField] private float npcHeight = 1.8f;
        [SerializeField] private CandleHolder candleHolder;
        [SerializeField] private ClueManager clueManager;
        [SerializeField] private GameObject InteractPrompt;
        [SerializeField] private GameObject DialogBox;
        [SerializeField] private TMP_Text DialogueText;
        [SerializeField] private GameObject NextLinePrompt;
        [SerializeField] private TMP_Text SpeakerNameText;
        [SerializeField] private FootstepAudio footstepAudio;
        
        [SerializeField] private float TypeSpeed = 0.02f;

        [Tooltip("Lines longer than this are shown as several dialog boxes (the journal still gets one entry)")]
        [SerializeField] private int maxCharsPerBox = 120;

        // What the dialog box actually shows: _lines with long lines split into several boxes
        private readonly List<string> _displayLines = new();
        private readonly List<string> _displayGroups = new();

        private int lineIndex = 0;
        
        private InputAction _interactAction;
        private ConversationListUI conversationListUI;
        private bool conversationSaved = false;
        private bool isTyping;
        public PlayerMovement player;
        public Camera PlayerCamera;
        public LayerMask playerLayer;
        int originalMask;

        
        private bool isInteracting = false;
        private bool canInteract = false;
        public bool IsInteracting => isInteracting;

        // All NPCs share one "press E to talk" prompt, so it shows while at least one NPC can be talked to.
        private static readonly HashSet<Dialog> NpcsInRange = new();

        // True while the player is looking at an NPC they can talk to (used by the crosshair ring)
        public static bool AnyNpcLookedAt => NpcsInRange.Count > 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => NpcsInRange.Clear();

        private void Awake()
        {
            // using the new input systems interact button E for keyboard
            _interactAction = InputSystem.actions.FindAction("Interact");
            dialogueCamera.Priority = inactivePriority;

            // NPC prefabs can't reference the scene's player, so find it when it isn't set in the inspector
            if (PlayerCamera == null) PlayerCamera = Camera.main;
            if (player == null) player = FindAnyObjectByType<PlayerMovement>();
            if (footstepAudio == null) footstepAudio = FindFirstObjectByType<FootstepAudio>();
            if (candleHolder == null) candleHolder = FindFirstObjectByType<CandleHolder>();
        }

        private void OnDisable()
        {
            SetCanInteract(false);
        }

        // Only change the shared prompt when this NPC's state changes, instead of every frame
        private void SetCanInteract(bool value)
        {
            canInteract = value;
            if (value) NpcsInRange.Add(this);
            else NpcsInRange.Remove(this);

            if (InteractPrompt != null)
                InteractPrompt.SetActive(NpcsInRange.Count > 0);

            // Hide the crosshair while the "press E to talk" prompt is showing
            // if (value) PlayerHud.HideCrosshair(this);
            // else PlayerHud.ShowCrosshair(this);
        }

        private void Update()
        {
            if (Time.timeScale == 0f) return;

            if (!isInteracting)
            {
                bool shouldInteract = IsLookedAt();
                if (shouldInteract != canInteract)
                    SetCanInteract(shouldInteract);
            }

            bool pressed = _interactAction.WasPressedThisFrame();

            if (canInteract && !isInteracting && pressed)
            {
                StartDialogue();
            }
            else if (isInteracting && pressed)
            {
                if (isTyping) SkipTyping();
                else NextLine();
            }
        }
        
        private void SkipTyping()
        {
            StopAllCoroutines();
            DialogueText.maxVisibleCharacters = int.MaxValue;
            FinishLine();
        }
        
        private void FinishLine()
        {
            isTyping = false;
            NextLinePrompt.SetActive(true);
        }

        private bool IsLookedAt()
        {
            Transform cam = PlayerCamera.transform;
            Vector3 bottom = transform.position;
            Vector3 top = bottom + Vector3.up * npcHeight;

            for (int i = 0; i <= 4; i++)
            {
                Vector3 point = Vector3.Lerp(bottom, top, i / 4f);

                if (Vector3.Distance(player.transform.position, point) > interactDistance) continue;

                Vector3 toPoint = point - cam.position;
                if (Vector3.Dot(cam.forward, toPoint) <= 0f) continue;
                if (Vector3.Cross(cam.forward, toPoint).magnitude <= lookRadius)
                    return true;
            }
            return false;
        }

        // start dialogue and turn on dialogue panels while turning off interaction panel
        private void StartDialogue()
        {
            if (candleHolder != null) candleHolder.SetCandleVisible(false);
            player.SetCanMove(false);
            candleHolder.SetCandleVisible(false);
            SuspectData suspect = System.Array.Find(
                Localization.Suspects,
                s => s.character_id == characterId
            );

            bool wasAlreadyMet = suspect != null && suspect.has_been_met;

            Localization.MarkSuspectAsMet(characterId);

            if (!wasAlreadyMet)
            {
                JournalNotificationManager.Instance.ShowNotification(
                    "Suspect in journal is updated"
                );
            }

            SuspectListUI suspectList = FindFirstObjectByType<SuspectListUI>();
            if (suspectList != null)
            {
                suspectList.RefreshSuspectEntries();
            }
            originalMask = PlayerCamera.cullingMask;
            PlayerCamera.cullingMask &= ~playerLayer;
            _lines.Clear();
            _lineKeys.Clear();
            _groups.Clear();
            clues.Clear();

            for (int i = 1; Localization.Has($"{dialogId}_line_{i}"); i++)
            {
                string key = $"{dialogId}_line_{i}";
                _groups.Add(Localization.GetGroup(key));
                _lineKeys.Add(key);
                _lines.Add(Localization.Get(key));
                clues.Add(null);
            }
            
            // Generated lines from the current case
            var caseManager = CaseManager.Instance;
            if (_groups.Count > 0)
            {
                string speakerName = !string.IsNullOrEmpty(characterId)
                    ? caseManager.GetDisplayName(characterId)
                    : _groups[0];
                Debug.Log("Speaker name: " + speakerName);
            }

            // Also find the conversation list while the journal is closed (inactive)
            if (conversationListUI == null)
                conversationListUI = FindFirstObjectByType<ConversationListUI>(FindObjectsInactive.Include);

            // No journal in the scene: skip the conversation list, but keep going so the clues still get added
            if (!string.IsNullOrEmpty(characterId) && caseManager != null && conversationListUI != null)
            {
                string speakerName = caseManager.GetDisplayName(characterId);
                conversationListUI.AddConversation(characterId, speakerName);
            }
            // DEMO ONLY: the presentation case replaces the generated lines with its own
            if (PresentationCase.Active != null && !string.IsNullOrEmpty(characterId))
            {
                string speakerName = caseManager != null ? caseManager.GetDisplayName(characterId) : characterId;
                foreach (string line in PresentationCase.Active.GetLines(characterId))
                {
                    _groups.Add(speakerName);
                    _lineKeys.Add("");
                    _lines.Add(line);
                    clues.Add(null);
                }
            }
            else if (caseManager != null && !string.IsNullOrEmpty(characterId))
            {
                string speakerName = caseManager.GetDisplayName(characterId);
                var generatedLines = caseManager.GetLinesFor(characterId);
                foreach (GenClue clue in generatedLines)
                {
                    _groups.Add(speakerName);
                    _lineKeys.Add("");
                    _lines.Add(caseManager.Render(clue));
                    clues.Add(clue);
                }
            }
            if (conversationListUI != null)
            {
                // Also pass the speaker and generator clue, so the line can be handed in as evidence
                for (int i = 0; i < _lines.Count; i++)
                {
                    conversationListUI.AddConversationLine(characterId, _lines[i], _groups[i], clues[i]);
                }
            }
            if (_lines.Count == 0) return;

            // Split long lines over several dialog boxes; the journal above already got the full lines
            _displayLines.Clear();
            _displayGroups.Clear();
            for (int i = 0; i < _lines.Count; i++)
            {
                int before = _displayLines.Count;
                SplitLine(_lines[i], maxCharsPerBox, _displayLines);
                for (int j = before; j < _displayLines.Count; j++)
                    _displayGroups.Add(_groups[i]);
            }

            SetCanInteract(false);
            isInteracting = true;
            if (footstepAudio != null) footstepAudio.SetFootstepsEnabled(false);
            PlayerHud.Hide(this);
            dialogueCamera.Priority = activePriority;
            DialogueText.text = "";
            NextLinePrompt.SetActive(false);
            DialogBox.SetActive(true);
            lineIndex = 0;
            StartCoroutine(WriteLine());
        }

        // stop all dialogue and turn off all panels
        private void EndDialogue()
        {
            if (candleHolder != null) candleHolder.SetCandleVisible(true);
            PlayerCamera.cullingMask = originalMask; 
            player.SetCanMove(true);
            if (footstepAudio != null) footstepAudio.SetFootstepsEnabled(true);
            StopAllCoroutines();
            isInteracting = false;
            PlayerHud.Show(this);
            dialogueCamera.Priority = inactivePriority;
            DialogueText.text = "";
            NextLinePrompt.SetActive(false);
            DialogBox.SetActive(false);
            candleHolder.SetCandleVisible(true); 
            if (SpeakerNameText != null) SpeakerNameText.text = "";

            // first conversation ever: explain where conversations end up
            TutorialManager.ShowAfterConversation();
        }

        // write line in typewriter way for each character in the sentence
        private IEnumerator WriteLine()
        {
            if (SpeakerNameText != null)
            {
                var cm = CaseManager.Instance;
                SpeakerNameText.text = (cm != null && !string.IsNullOrEmpty(characterId))
                    ? cm.GetDisplayName(characterId)
                    : _displayGroups[lineIndex];
            }

            isTyping = true;
            DialogueText.text = _displayLines[lineIndex];
            DialogueText.maxVisibleCharacters = 0;
            DialogueText.ForceMeshUpdate();
            int totalChars = DialogueText.textInfo.characterCount;

            for (int i = 1; i <= totalChars; i++)
            {
                DialogueText.maxVisibleCharacters = i;
                yield return new WaitForSeconds(TypeSpeed);
            }
            FinishLine();
        }

        // counts how many lines there are and ends dialogue when the end is reached
        private void NextLine()
        {
            DialogueText.text = "";
            NextLinePrompt.SetActive(false);

            lineIndex++;
            
            if (lineIndex >= _displayLines.Count)
            {
                EndDialogue();
                return;
            }
            StartCoroutine(WriteLine());
        }

        // Cuts a line into parts of at most maxChars, of roughly equal length,
        // preferring to cut after a sentence (". ", "! ", "? ", ", ") and otherwise at a space.
        private static void SplitLine(string line, int maxChars, List<string> parts)
        {
            line = (line ?? "").Trim();
            if (maxChars <= 0)
            {
                parts.Add(line);
                return;
            }

            while (line.Length > maxChars)
            {
                int boxesLeft = Mathf.CeilToInt(line.Length / (float)maxChars);
                int target = line.Length / boxesLeft;
                int cut = FindBreak(line, target, maxChars);
                parts.Add(line.Substring(0, cut).Trim());
                line = line.Substring(cut).Trim();
            }
            if (line.Length > 0 || parts.Count == 0) parts.Add(line);
        }

        // Best place to cut: a sentence end near the target, else a space near the target, else a hard cut
        private static int FindBreak(string line, int target, int maxChars)
        {
            int minCut = maxChars / 3; // don't leave a tiny first part
            int best = -1;
            int bestScore = int.MaxValue;

            for (int i = minCut; i <= maxChars && i < line.Length; i++)
            {
                if (line[i] != ' ') continue;
                char prev = line[i - 1];
                bool sentenceEnd = prev == '.' || prev == '!' || prev == '?';
                bool comma = prev == ',' || prev == ';' || prev == ':';

                // distance from the target, with a big bonus for clean sentence breaks
                int score = Mathf.Abs(i - target) - (sentenceEnd ? maxChars : comma ? maxChars / 3 : 0);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = i;
                }
            }
            return best > 0 ? best : maxChars;
        }
    }
}