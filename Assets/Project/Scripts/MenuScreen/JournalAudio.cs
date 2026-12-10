using UnityEngine;

public class JournalAudio : MonoBehaviour
{
    [Header("Audio Source")]
    [SerializeField] private AudioSource audioSource;

    [Header("Journal Sounds")]
    [SerializeField] private AudioClip journalOpen;
    [SerializeField] private AudioClip journalClose;
    [SerializeField] private AudioClip journalPageTurn;

    public void PlayJournalOpen()
    {
        audioSource.PlayOneShot(journalOpen);
    }

    public void PlayJournalClose()
    {
        audioSource.PlayOneShot(journalClose);
    }

    public void PlayPageTurn()
    {
        audioSource.PlayOneShot(journalPageTurn);
    }
}