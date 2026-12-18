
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

    private bool footstepsEnabled = true;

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

        // Stop footsteps when disabled or game is paused.
        if (!footstepsEnabled || Time.timeScale <= 0f)
        {
            StopFootsteps();
            return;
        }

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

    public void SetFootstepsEnabled(bool enabled)
    {
        footstepsEnabled = enabled;

        if (!enabled)
            StopFootsteps();
    }

    private void StopFootsteps()
    {
        stepTimer = 0f;

        if (footstepSource != null)
            footstepSource.Stop();
    }

    private void PlayFootstep()
    {
        if (footstepClips == null || footstepClips.Length == 0)
            return;

        int randomIndex = Random.Range(0, footstepClips.Length);

        if (footstepClips.Length > 1)
        {
            while (randomIndex == lastClipIndex)
            {
                randomIndex = Random.Range(0, footstepClips.Length);
            }
        }

        lastClipIndex = randomIndex;

        footstepSource.pitch = Random.Range(minPitch, maxPitch);

        footstepSource.PlayOneShot(
            footstepClips[randomIndex],
            footstepVolume
        );
    }
}
