// How a case ended. Failed: target or culprit wrong. Weak: both right, little evidence. Strong: both right, enough evidence.
public enum CaseOutcome { Failed, Weak, Strong }

// Everything the result screen shows, worked out by AccuseManager when the player signs.
public class CaseResult
{
    public CaseOutcome outcome;

    // Seconds the investigation took
    public float time;

    // 0 for a failed case
    public int caseSolvedPoints;

    public int correctEvidence;
    public int pointsPerEvidence;
    public int evidencePoints;

    // Strong cases in a row, this one included. 0 when this case isn't strong.
    public int streak;
    // 0 when this case isn't strong
    public int strongBonus;

    // Points for this case
    public int casePoints;
    // All points so far. Not kept between cases yet, so the same as casePoints.
    public int totalPoints;
}
