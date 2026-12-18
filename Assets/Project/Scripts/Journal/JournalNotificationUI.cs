using System.Collections;
using TMPro;
using UnityEngine;

public class JournalNotificationUI : MonoBehaviour
{
   // [Header("Audio Source")]
   // [SerializeField] private AudioSource audioSource;
    
   // [Header("Notification write sound")]
   // [SerializeField] private AudioClip notificationSound;
    
    
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private float displayDuration = 3f;

    public void Show(string message)
    {
        messageText.text = message;
        gameObject.SetActive(true);

        StopAllCoroutines();
        StartCoroutine(HideAfterDelay());
        //audioSource.PlayOneShot(notificationSound);
    }

    private IEnumerator HideAfterDelay()
    {
        yield return new WaitForSeconds(displayDuration);
        Destroy(gameObject);
    }
}