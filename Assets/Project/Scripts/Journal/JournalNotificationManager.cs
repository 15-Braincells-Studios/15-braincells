using UnityEngine;

public class JournalNotificationManager : MonoBehaviour
{
     [Header("Audio Source")]
     [SerializeField] private AudioSource audioSource;
    
     [Header("Notification write sound")]
     [SerializeField] private AudioClip notificationSound;
    
    public static JournalNotificationManager Instance { get; private set; }

    [SerializeField] private Transform notificationContainer;
    [SerializeField] private JournalNotificationUI notificationPrefab;
    
    private void Awake()
    {
        Instance = this;
    }

    public void ShowNotification(string message)
    {
        JournalNotificationUI notification = Instantiate(
            notificationPrefab,
            notificationContainer
        );
        notification.Show(message);

        // Not set in every scene: a missing sound must not break the dialogue or clue code that called this
        if (audioSource != null && notificationSound != null)
            audioSource.PlayOneShot(notificationSound);
    }
}