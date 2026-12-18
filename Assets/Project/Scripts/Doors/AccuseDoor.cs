using UnityEngine;

// Any number of these can be in a scene; they all share one accuse screen.
// Other scripts don't need a reference to a specific door: they use AccuseDoor.Current,
// AccuseDoor.AnyOpened and AccuseDoor.AnyAccused instead.
public class AccuseDoor : MonoBehaviour
{
    [Header("UI")]
    public GameObject accuseCanvas;

    [Header("Player control")]
    [Tooltip("Scripts to disable while the popup is open (player movement, camera look, interaction...). " +
             "If left empty, the PlayerMovement in the scene is used.")]
    public MonoBehaviour[] disableWhileOpen;
    [Tooltip("Silenced while the popup is open. Found in the scene if left empty.")]
    [SerializeField] private FootstepAudio footstepAudio;

    // The door whose accuse screen is open right now, or null when none is
    public static AccuseDoor Current { get; private set; }

    // True once the player has accused at any door: none of them can be used again
    public static bool AnyAccused { get; private set; }

    // Raised every time an accuse screen opens, at any door (AccuseManager fills in the journal's marks)
    public static event System.Action AnyOpened;

    public bool IsOpen => Current == this;

    // True once the player has accused, so the door can't be used again
    public bool HasAccused => AnyAccused;

    // How many doors exist right now. When the last one is destroyed (the level unloads)
    // the case is over, so the next time the level loads the player can accuse again.
    private static int doorCount;

    // Statics survive between play sessions when domain reload is turned off
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Current = null;
        AnyAccused = false;
        AnyOpened = null;
        doorCount = 0;
    }

    private void Awake()
    {
        doorCount++;

        // Without this the player could walk and look around behind the accuse screen
        if (disableWhileOpen == null || disableWhileOpen.Length == 0)
        {
            PlayerMovement player = FindFirstObjectByType<PlayerMovement>();
            if (player != null)
                disableWhileOpen = new MonoBehaviour[] { player };
        }

        if (footstepAudio == null)
            footstepAudio = FindFirstObjectByType<FootstepAudio>();
    }

    private void OnDestroy()
    {
        if (Current == this)
            Current = null;

        // Statics outlive the scene: without this, accusing once blocked the doors
        // (and Escape, via PauseMenuManager) the next time the level was loaded
        doorCount--;
        if (doorCount <= 0)
        {
            doorCount = 0;
            Current = null;
            AnyAccused = false;
        }
    }

    public void Interact()
    {
        // Only one accuse screen at a time, and never after accusing
        if (Current != null || AnyAccused) return;
        OpenAccuseScreen();
    }

    public void OpenAccuseScreen()
    {
        Current = this;
        accuseCanvas.SetActive(true);
        AnyOpened?.Invoke();

        SetPlayerControl(false);
        PlayerHud.Hide(this);

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    // Back to the game (Cancel button or Escape via PauseMenuManager).
    // The Cancel button is wired to one door, but closes the screen of whichever door opened it.
    public void CloseAccuseScreen()
    {
        if (!IsOpen)
        {
            if (Current != null) Current.CloseAccuseScreen();
            return;
        }

        Current = null;
        accuseCanvas.SetActive(false);

        SetPlayerControl(true);
        PlayerHud.Show(this);

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }

    // Called when the player signs. The canvas stays open so they can review their answers,
    // but Cancel/Escape and the doors themselves can't be used anymore.
    public void LockAccusation()
    {
        AnyAccused = true;
    }

    // After an accusation hide the canvas, but leave the player frozen.
    // The HUD stays hidden too (no PlayerHud.Show), since the result screen comes next.
    public void FinishAccusation()
    {
        if (Current == this)
            Current = null;
        AnyAccused = true;
        accuseCanvas.SetActive(false);
    }

    private void SetPlayerControl(bool enabled)
    {
        foreach (var script in disableWhileOpen)
            if (script != null) script.enabled = enabled;

        // Disabling movement leaves the CharacterController's last velocity in place,
        // so FootstepAudio would keep "walking" behind the accuse screen
        if (footstepAudio != null)
            footstepAudio.SetFootstepsEnabled(enabled);
    }
}
