using System;
using System.Collections;
using System.Collections.Generic;
using Project.Scripts.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class ResultScreen : MonoBehaviour
{
    // Text keys in Resources/English.json (group "Result Screen").
    // The fixed labels on the canvas use a LocalizedText component instead.
    private const string StrongTitleKey = "result_strong";
    private const string WeakTitleKey = "result_weak";
    private const string FailedTitleKey = "result_failed";
    private const string EvidenceLabelKey = "result_evidence";   // {0} = points per evidence, {1} = how many were correct
    private const string BonusLabelKey = "result_bonus";         // {0} = strong cases in a row, this one included

    [Header("Navigation")] [SerializeField]
    private string mainMenuScene;

    [Header("Title")]
    public TMP_Text titleText;

    [Header("Rows")]
    public TMP_Text timeValue;
    public TMP_Text caseSolvedValue;
    [Tooltip("Its text is filled in from the result_evidence text.")]
    public TMP_Text evidenceLabel;
    public TMP_Text evidenceValue;
    [Tooltip("Only shown for a strong case.")]
    public GameObject bonusRow;
    [Tooltip("Its text is filled in from the result_bonus text.")]
    public TMP_Text bonusLabel;
    public TMP_Text bonusValue;
    public TMP_Text caseValue;
    public TMP_Text totalValue;

    [Header("Colours")]
    public Color strongColor = new Color32(0x2E, 0x6B, 0x2F, 0xFF); // dark green
    public Color weakColor   = new Color32(0x8A, 0x5A, 0x00, 0xFF); // dark amber
    public Color failedColor = new Color32(0x8B, 0x1E, 0x1E, 0xFF); // dark red

    [Header("Reveal animation")]
    [Tooltip("Everything from the title down appears one by one, in hierarchy order. This is shown last.")]
    public GameObject returnButton;
    [Tooltip("Seconds for a row to fade in.")]
    public float fadeDuration = 0.25f;
    [Tooltip("Seconds for a score to count up from 0.")]
    public float countDuration = 0.8f;
    [Tooltip("Pause between one row and the next.")]
    public float stepDelay = 0.25f;
    [Tooltip("A finished score briefly grows to this size and settles back.")]
    public float popScale = 1.25f;
    public float popDuration = 0.2f;
    [Tooltip("Clicking or pressing a key shows everything at once.")]
    public bool allowSkip = true;

    // Ignore input this soon after showing, so the press that closed the accuse screen doesn't skip
    private const float SkipGrace = 0.3f;

    private struct Counter
    {
        public TMP_Text text;
        public float target;
        public Func<float, string> format;
    }

    private readonly List<Counter> counters = new List<Counter>();
    private readonly List<CanvasGroup> revealGroups = new List<CanvasGroup>();
    private Coroutine revealRoutine;
    private bool skipRequested;
    private float shownAt;

    public void Show(CaseResult result)
    {
        switch (result.outcome)
        {
            case CaseOutcome.Strong:
                titleText.text = Localization.Get(StrongTitleKey);
                titleText.color = strongColor;
                break;
            case CaseOutcome.Weak:
                titleText.text = Localization.Get(WeakTitleKey);
                titleText.color = weakColor;
                break;
            default:
                titleText.text = Localization.Get(FailedTitleKey);
                titleText.color = failedColor;
                break;
        }

        counters.Clear();
        AddCounter(timeValue, result.time, FormatTime);
        AddCounter(caseSolvedValue, result.caseSolvedPoints, FormatPoints);

        SetText(evidenceLabel, string.Format(Localization.Get(EvidenceLabelKey), result.pointsPerEvidence, result.correctEvidence));
        AddCounter(evidenceValue, result.evidencePoints, FormatPoints);

        // The bonus only exists for a strong case
        bool strong = result.outcome == CaseOutcome.Strong;
        if (bonusRow != null)
            bonusRow.SetActive(strong);
        if (strong)
        {
            SetText(bonusLabel, string.Format(Localization.Get(BonusLabelKey), result.streak));
            AddCounter(bonusValue, result.strongBonus, FormatPoints);
        }

        AddCounter(caseValue, result.casePoints, FormatPoints);
        AddCounter(totalValue, result.totalPoints, FormatPoints);

        gameObject.SetActive(true);

        if (revealRoutine != null)
            StopCoroutine(revealRoutine);
        revealRoutine = StartCoroutine(Reveal());
    }

    private void Update()
    {
        if (!allowSkip || revealRoutine == null || skipRequested) return;
        if (Time.unscaledTime - shownAt < SkipGrace) return;

        if (SkipPressed())
            skipRequested = true;
    }

    private static bool SkipPressed()
    {
        return (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            || (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            || (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);
    }

    // Time.timeScale is 0 while the result shows, so everything here runs on unscaled time
    private IEnumerator Reveal()
    {
        skipRequested = false;
        shownAt = Time.unscaledTime;

        // The letterhead above the title is there from the start; the rest is hidden until its turn
        List<Transform> steps = new List<Transform>();
        bool fromTitle = false;
        foreach (Transform child in titleText.transform.parent)
        {
            if (child == titleText.transform) fromTitle = true;
            if (fromTitle && child.gameObject.activeSelf) steps.Add(child);
        }
        if (returnButton != null) steps.Add(returnButton.transform);

        revealGroups.Clear();
        foreach (Transform step in steps)
            revealGroups.Add(Hide(step));

        foreach (Counter counter in counters)
            SetText(counter.text, counter.format(0f));

        for (int i = 0; i < steps.Count && !skipRequested; i++)
        {
            // Spacers have nothing to show: don't wait on them
            if (steps[i].GetComponentInChildren<UnityEngine.UI.Graphic>() == null)
            {
                revealGroups[i].alpha = 1f;
                continue;
            }

            yield return Fade(revealGroups[i]);

            if (steps[i] == titleText.transform)
                yield return Pop(titleText.transform);

            foreach (Counter counter in counters)
                if (counter.text != null && counter.text.transform.IsChildOf(steps[i]))
                    yield return Count(counter);

            if (i < steps.Count - 1)
                yield return Wait(stepDelay);
        }

        ShowEverything();
        revealRoutine = null;
    }

    private CanvasGroup Hide(Transform step)
    {
        CanvasGroup group = step.GetComponent<CanvasGroup>();
        if (group == null)
            group = step.gameObject.AddComponent<CanvasGroup>();

        // Hidden with alpha, not SetActive, so the layout doesn't shift as rows appear
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
        return group;
    }

    private IEnumerator Fade(CanvasGroup group)
    {
        for (float elapsed = 0f; elapsed < fadeDuration && !skipRequested; elapsed += Time.unscaledDeltaTime)
        {
            group.alpha = elapsed / fadeDuration;
            yield return null;
        }
        group.alpha = 1f;
        group.interactable = true;
        group.blocksRaycasts = true;
    }

    private IEnumerator Count(Counter counter)
    {
        // Nothing to count up to: just leave the 0
        if (counter.target <= 0f) yield break;

        for (float elapsed = 0f; elapsed < countDuration && !skipRequested; elapsed += Time.unscaledDeltaTime)
        {
            float eased = 1f - Mathf.Pow(1f - elapsed / countDuration, 3f);   // fast at first, slowing down
            SetText(counter.text, counter.format(counter.target * eased));
            yield return null;
        }
        SetText(counter.text, counter.format(counter.target));

        yield return Pop(counter.text.transform);
    }

    private IEnumerator Pop(Transform target)
    {
        for (float elapsed = 0f; elapsed < popDuration && !skipRequested; elapsed += Time.unscaledDeltaTime)
        {
            float progress = elapsed / popDuration;
            target.localScale = Vector3.one * Mathf.Lerp(popScale, 1f, progress * progress);
            yield return null;
        }
        target.localScale = Vector3.one;
    }

    private IEnumerator Wait(float seconds)
    {
        for (float elapsed = 0f; elapsed < seconds && !skipRequested; elapsed += Time.unscaledDeltaTime)
            yield return null;
    }

    // End state of the animation, also used when it is skipped
    private void ShowEverything()
    {
        foreach (CanvasGroup group in revealGroups)
        {
            group.alpha = 1f;
            group.interactable = true;
            group.blocksRaycasts = true;
        }

        foreach (Counter counter in counters)
        {
            SetText(counter.text, counter.format(counter.target));
            if (counter.text != null) counter.text.transform.localScale = Vector3.one;
        }

        titleText.transform.localScale = Vector3.one;
    }

    private void AddCounter(TMP_Text text, float target, Func<float, string> format)
    {
        if (text == null) return;
        counters.Add(new Counter { text = text, target = target, format = format });
    }

    private static string FormatTime(float seconds) => TimeSpan.FromSeconds(seconds).ToString(@"mm\:ss");

    private static string FormatPoints(float points) => Mathf.RoundToInt(points).ToString();

    private static void SetText(TMP_Text text, string value)
    {
        if (text != null)
            text.text = value;
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;   // AccuseManager sets this to 0 when the result shows
        SceneManager.LoadScene(mainMenuScene);
    }
}
