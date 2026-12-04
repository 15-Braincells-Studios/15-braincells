using System.Collections;
using UnityEngine;

// Shows a tutorial when this GameObject is switched on, e.g. on a UI panel that opens
// for an action (inspect panel, journal, dialogue box).
public class TutorialOnEnable : MonoBehaviour
{
    [SerializeField] private TutorialData tutorial;

    private void OnEnable()
    {
        StartCoroutine(ShowIfStillOn());
    }

    // Wait a frame first: some panels start switched on and get hidden in Start (like InspectPanel).
    // Hiding the object stops this coroutine, so those don't show the tutorial when the scene loads.
    private IEnumerator ShowIfStillOn()
    {
        yield return null;
        TutorialManager.Show(tutorial);
    }
}
