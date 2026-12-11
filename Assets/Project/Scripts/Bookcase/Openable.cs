using UnityEngine;

// Anything the player can open and close with Interact (drawers, doors, lids)
public abstract class Openable : MonoBehaviour
{
    [Header("Sound (optional)")]
    [SerializeField] private AudioClip openSound;
    [SerializeField] private AudioClip closeSound;

    private AudioSource audioSource;
    private bool closeSoundPending;

    protected bool IsOpen { get; private set; }

    public void Toggle()
    {
        IsOpen = !IsOpen;

        // wake up Update so the part starts moving; it switches itself off again once it's there
        enabled = true;

        if (IsOpen)
        {
            closeSoundPending = false;
            PlaySound(openSound);
        }
        else
        {
            closeSoundPending = true;
        }
    }

    // Call when the part is fully shut, so the close sound lines up with it
    protected void ReachedClosed()
    {
        if (!closeSoundPending) return;

        closeSoundPending = false;
        PlaySound(closeSound);
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip == null) return;

        // shared source on this object or a parent (e.g. one for both cabinet doors)
        if (audioSource == null) audioSource = GetComponentInParent<AudioSource>();
        if (audioSource != null) audioSource.PlayOneShot(clip);
    }
}
