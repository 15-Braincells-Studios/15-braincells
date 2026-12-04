using System.Collections;
using UnityEngine;

// Shows a tutorial when the scene starts (e.g. General controls).
public class TutorialOnStart : MonoBehaviour
{
    [SerializeField] private TutorialData tutorial;

    [Tooltip("Seconds to wait after the scene starts (real time).")]
    [SerializeField, Min(0f)] private float delay = 0.5f;

    private IEnumerator Start()
    {
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
        TutorialManager.Show(tutorial);
    }
}
