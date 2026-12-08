using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Put on a Button: clicking it makes every tutorial show again.
[RequireComponent(typeof(Button))]
public class ResetTutorialsButton : MonoBehaviour
{
    [SerializeField] private TMP_Text label;
    [SerializeField] private string defaultText = "Reset tutorials";
    [SerializeField] private string doneText = "Tutorials reset";

    private void Awake()
    {
        GetComponent<Button>().onClick.AddListener(ResetTutorials);
    }

    private void OnEnable()
    {
        if (label != null) label.text = defaultText;
    }

    private void ResetTutorials()
    {
        TutorialProgress.ResetAll();
        if (label != null) label.text = doneText;
    }
}
