using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ResultScreen : MonoBehaviour
{
    [Header("Navigation")] [SerializeField]
    private string mainMenuScene;

    [Header("Title")]
    public TMP_Text titleText;
    public string failedTitle = "Failed Case";
    public string weakTitle = "Weak Case";
    public string strongTitle = "Strong Case";

    [Header("Rows")]
    public TMP_Text timeValue;
    public TMP_Text caseSolvedValue;
    [Tooltip("Its text is filled in: see evidenceLabelFormat.")]
    public TMP_Text evidenceLabel;
    public TMP_Text evidenceValue;
    [Tooltip("Only shown for a strong case.")]
    public GameObject bonusRow;
    [Tooltip("Its text is filled in: see bonusLabelFormat.")]
    public TMP_Text bonusLabel;
    public TMP_Text bonusValue;
    public TMP_Text caseValue;
    public TMP_Text totalValue;

    [Header("Row texts")]
    [Tooltip("{0} = points per evidence, {1} = how many were correct")]
    public string evidenceLabelFormat = "Correct Evidence: {0} × {1}";
    [Tooltip("{0} = strong cases in a row, this one included")]
    public string bonusLabelFormat = "Strong Case Bonus (streak {0})";

    [Header("Colours")]
    public Color strongColor = new Color32(0x2E, 0x6B, 0x2F, 0xFF); // dark green
    public Color weakColor   = new Color32(0x8A, 0x5A, 0x00, 0xFF); // dark amber
    public Color failedColor = new Color32(0x8B, 0x1E, 0x1E, 0xFF); // dark red

    public void Show(CaseResult result)
    {
        switch (result.outcome)
        {
            case CaseOutcome.Strong:
                titleText.text = strongTitle;
                titleText.color = strongColor;
                break;
            case CaseOutcome.Weak:
                titleText.text = weakTitle;
                titleText.color = weakColor;
                break;
            default:
                titleText.text = failedTitle;
                titleText.color = failedColor;
                break;
        }

        SetText(timeValue, TimeSpan.FromSeconds(result.time).ToString(@"mm\:ss"));
        SetText(caseSolvedValue, result.caseSolvedPoints.ToString());

        SetText(evidenceLabel, string.Format(evidenceLabelFormat, result.pointsPerEvidence, result.correctEvidence));
        SetText(evidenceValue, result.evidencePoints.ToString());

        // The bonus only exists for a strong case
        bool strong = result.outcome == CaseOutcome.Strong;
        if (bonusRow != null)
            bonusRow.SetActive(strong);
        if (strong)
        {
            SetText(bonusLabel, string.Format(bonusLabelFormat, result.streak));
            SetText(bonusValue, result.strongBonus.ToString());
        }

        SetText(caseValue, result.casePoints.ToString());
        SetText(totalValue, result.totalPoints.ToString());

        gameObject.SetActive(true);
    }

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
