
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class FootstepAudio : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CharacterController characterController;
    [SerializeField] private AudioSource footstepSource;

    [Header("Footstep Sounds")]
    [SerializeField] private AudioClip[] footstepClips;

    [Header("Footstep Settings")]
    [SerializeField] private float stepInterval = 0.45f;
    [SerializeField] private float movementThreshold = 0.15f;
    [SerializeField] private float footstepVolume = 0.8f;

    [Header("Pitch Variation")]
    [SerializeField] private float minPitch = 0.95f;
    [SerializeField] private float maxPitch = 1.05f;

    private float stepTimer;
    private int lastClipIndex = -1;

    private void Awake()
    {
        if (characterController == null)
            characterController = GetComponent<CharacterController>();

        if (footstepSource == null)
            footstepSource = GetComponent<AudioSource>();
    }

    private void LateUpdate()
    {
        if (characterController == null || footstepSource == null)
            return;

        // Get the player's horizontal movement speed.
        Vector3 velocity = characterController.velocity;
        velocity.y = 0f;

        bool isMoving = velocity.magnitude > movementThreshold;

        // Only play footsteps while moving on the ground.
        if (!characterController.isGrounded || !isMoving)
        {
            stepTimer = 0f;
            return;
        }

        stepTimer += Time.deltaTime;

        if (stepTimer >= stepInterval)
        {
            stepTimer -= stepInterval;
            PlayFootstep();
        }
    }

    private void PlayFootstep()
    {
        if (footstepClips == null || footstepClips.Length == 0)
            return;

        // Choose a random sound.
        int randomIndex = Random.Range(0, footstepClips.Length);

        // Avoid playing the same sound twice in a row.
        if (footstepClips.Length > 1)
        {
            while (randomIndex == lastClipIndex)
            {
                randomIndex = Random.Range(0, footstepClips.Length);
            }
        }

        lastClipIndex = randomIndex;

        // Slightly vary the pitch.
        footstepSource.pitch = Random.Range(minPitch, maxPitch);

        // Play the selected footstep.
        footstepSource.PlayOneShot(
            footstepClips[randomIndex],
            footstepVolume
        );
    }
}
