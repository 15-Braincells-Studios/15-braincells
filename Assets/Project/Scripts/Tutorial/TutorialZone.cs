using UnityEngine;

// Shows a tutorial the first time the player walks into this trigger collider.
[RequireComponent(typeof(Collider))]
public class TutorialZone : MonoBehaviour
{
    [SerializeField] private TutorialData tutorial;
    [SerializeField] private string playerTag = "Player";

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(playerTag))
            TutorialManager.Show(tutorial);
    }
}
