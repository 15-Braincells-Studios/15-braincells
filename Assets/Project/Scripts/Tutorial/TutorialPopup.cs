using System;
using System.Collections;
using TMPro;
using UnityEngine;

// One popup bubble. The bubble grows with its text (layout group + content size fitter on the prefab).
public class TutorialPopup : MonoBehaviour
{
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text bodyText;
    [SerializeField] private Transform controlsParent;
    [SerializeField] private TutorialControlRow controlRowPrefab;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private float fadeDuration = 0.3f;

    public void Show(TutorialData data, Action onFinished)
    {
        titleText.text = data.title;
        bodyText.text = data.body;
        bodyText.gameObject.SetActive(!string.IsNullOrEmpty(data.body));

        controlsParent.gameObject.SetActive(data.controls.Count > 0);
        foreach (TutorialData.ControlHint hint in data.controls)
            Instantiate(controlRowPrefab, controlsParent).Setup(hint);

        canvasGroup.alpha = 0f;
        StartCoroutine(Run(data.duration, onFinished));
    }

    private IEnumerator Run(float duration, Action onFinished)
    {
        yield return Fade(0f, 1f);

        float timeLeft = duration;
        while (timeLeft > 0f)
        {
            // Real time, so it keeps counting while time is frozen (e.g. inspecting).
            // While the pause menu is open the popup is hidden and the countdown holds.
            bool paused = PauseMenuManager.IsPaused;
            canvasGroup.alpha = paused ? 0f : 1f;
            if (!paused) timeLeft -= Time.unscaledDeltaTime;
            yield return null;
        }

        yield return Fade(1f, 0f);

        Destroy(gameObject);
        onFinished?.Invoke();
    }

    private IEnumerator Fade(float from, float to)
    {
        for (float t = 0f; t < fadeDuration; t += Time.unscaledDeltaTime)
        {
            canvasGroup.alpha = PauseMenuManager.IsPaused ? 0f : Mathf.Lerp(from, to, t / fadeDuration);
            yield return null;
        }
        canvasGroup.alpha = to;
    }
}
